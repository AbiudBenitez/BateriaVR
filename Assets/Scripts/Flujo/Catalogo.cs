using UnityEngine;

/// Las pistas que se pueden tocar, en orden.
///
/// ES UN ScriptableObject QUE RELLENA EL IMPORTADOR, no un barrido en tiempo de ejecución, y eso
/// no es una preferencia:
///
///   · `AssetDatabase` solo existe en el editor. Un selector que buscara los beatmaps con él
///     compilaría y funcionaría al darle a Play, y en el APK no encontraría ninguna pista.
///   · `Resources.LoadAll` sí funciona en el visor, pero mete en la carga inicial los WAV de
///     todas las pistas —28 MB— para enseñar cuatro rótulos.
///
/// Referenciado desde la escena, Unity mete en la build lo que esté aquí y nada más, y el
/// selector sabe qué hay sin cargar un solo sample.
///
/// EL ORDEN ES EL DEL IMPORTADOR, que ordena por nombre de archivo: 01, 02, 03, 04. Es el orden
/// de dificultad con el que `gen_practica.py` las numera, y el único que no depende de en qué
/// orden le devolvió los archivos el sistema.
[CreateAssetMenu(fileName = "Catalogo", menuName = "Batería/Catálogo de pistas")]
public sealed class Catalogo : ScriptableObject
{
    [Tooltip("Las pistas, en orden de dificultad. Lo rellena 'Batería/Importar pistas de " +
             "práctica': a mano se queda desordenado o incompleto en cuanto entre una pista " +
             "nueva, y el selector no tiene forma de notarlo.")]
    public Beatmap[] pistas = new Beatmap[0];

    public int Cuantas => pistas != null ? pistas.Length : 0;

    /// La pista `i`, o null si no existe. No revienta: un dato de un pad que ya no corresponde
    /// a ninguna pista no puede tumbar la aplicación a mitad de menú.
    public Beatmap Pista(int i)
        => pistas != null && i >= 0 && i < pistas.Length ? pistas[i] : null;

    /// Lo que dice el pad de cada pista.
    ///
    /// SALE DEL NOMBRE DEL ASSET Y NO DEL TÍTULO. Los títulos del JSON son frases —«Pulso
    /// básico, 80 BPM»— y un pad de 12 cm no las sostiene: en el visor se leería un borrón. El
    /// nombre del asset ya lleva lo que distingue una pista de otra y en el orden correcto:
    /// `02_Rock_80` es «ROCK 80».
    ///
    /// El título completo no se pierde: vive en el beatmap y es lo que hay que enseñar el día
    /// que haya una pantalla donde quepa.
    public string Etiqueta(int i)
    {
        var pista = Pista(i);
        return pista != null ? EtiquetaDe(pista.name) : "";
    }

    /// `02_Rock_80` → `ROCK 80`. Pura: se prueba sin assets.
    ///
    /// Quita el número de orden, cambia los guiones bajos por espacios y pone mayúsculas. Si
    /// alguien renombra un asset y el resultado sale vacío, devuelve el nombre tal cual: un pad
    /// con un nombre raro se puede golpear; un pad sin rótulo no se sabe qué es.
    public static string EtiquetaDe(string nombreDelAsset)
    {
        if (string.IsNullOrEmpty(nombreDelAsset)) return "";

        string[] trozos = nombreDelAsset.Split('_');
        var sb = new System.Text.StringBuilder();

        for (int i = 0; i < trozos.Length; i++)
        {
            string t = trozos[i].Trim();
            if (t.Length == 0) continue;

            // El número de orden se cae: es para ordenar la carpeta, no para leerse. Solo el
            // primer trozo, porque «80» y «120» son números que SÍ hay que leer.
            if (i == 0 && EsNumero(t)) continue;

            if (sb.Length > 0) sb.Append(' ');
            sb.Append(t.ToUpperInvariant());
        }

        return sb.Length > 0 ? sb.ToString() : nombreDelAsset.ToUpperInvariant();
    }

    // ------------------------------------------------------------------ grupos y velocidades
    //
    // EL SELECTOR SON DOS PASOS: primero qué ritmo, después qué tan rápido. Lo que lo hace
    // posible sin inventar metadatos es que el nombre del asset YA lleva las dos cosas:
    //
    //     02_Rock_80   →   orden 02 · ritmo ROCK · 80 BPM
    //
    // El ritmo agrupa y el número ordena dentro del grupo. Añadir una variante es añadir un
    // archivo que siga el nombre, y el selector la coloca donde va sin tocar código.

    /// El ritmo al que pertenece una pista: el trozo de en medio del nombre.
    ///
    /// Si el nombre no tiene tres trozos, el ritmo es el nombre entero. Un asset mal nombrado
    /// acaba en un grupo propio, que se ve raro en el selector; descartarlo lo dejaría fuera y
    /// nadie lo echaría en falta.
    public static string RitmoDe(string nombreDelAsset)
    {
        if (string.IsNullOrEmpty(nombreDelAsset)) return "";

        string[] trozos = nombreDelAsset.Split('_');
        var medio = new System.Collections.Generic.List<string>();

        for (int i = 0; i < trozos.Length; i++)
        {
            string t = trozos[i].Trim();
            if (t.Length == 0) continue;
            if (i == 0 && EsNumero(t)) continue;                      // el orden de la carpeta
            if (i == trozos.Length - 1 && EsNumero(t)) continue;      // el tempo
            medio.Add(t.ToUpperInvariant());
        }

        return medio.Count > 0 ? string.Join(" ", medio.ToArray())
                               : nombreDelAsset.ToUpperInvariant();
    }

    /// Los ritmos del catálogo, en el orden en que aparecen. Sin repetir.
    public string[] Ritmos()
    {
        var vistos = new System.Collections.Generic.List<string>();
        for (int i = 0; i < Cuantas; i++)
        {
            var pista = Pista(i);
            if (pista == null) continue;

            string ritmo = RitmoDe(pista.name);
            if (!vistos.Contains(ritmo)) vistos.Add(ritmo);
        }
        return vistos.ToArray();
    }

    /// Los índices de pista de un ritmo, de más lento a más rápido.
    ///
    /// ORDENADOS POR BPM Y NO POR NOMBRE. El número del nombre es el mismo dato, pero el que
    /// manda es el del beatmap: es el que usa el reloj, y si alguna vez discreparan, el selector
    /// tiene que llamar «lento» al que de verdad suena lento.
    public int[] PistasDelRitmo(string ritmo)
    {
        var cuales = new System.Collections.Generic.List<int>();
        for (int i = 0; i < Cuantas; i++)
        {
            var pista = Pista(i);
            if (pista != null && RitmoDe(pista.name) == ritmo) cuales.Add(i);
        }

        cuales.Sort((a, b) => Pista(a).bpm.CompareTo(Pista(b).bpm));
        return cuales.ToArray();
    }

    /// Lo que dice el pad de una velocidad: LENTO, MEDIO, RÁPIDO.
    ///
    /// PALABRAS Y NO CIFRAS, porque lo que el jugador elige es dificultad: «lo que varía es la
    /// velocidad en la que lo juegas». El BPM exacto sí queda en el beatmap y en el registro,
    /// que es donde hace falta para comparar sesiones.
    ///
    /// Con un número de velocidades que no sean dos o tres, se cae a la cifra: inventar una
    /// escala de cinco palabras para algo que nadie ha pedido sería adivinar.
    public static string EtiquetaDeVelocidad(int cuantas, int posicion, double bpm)
    {
        if (cuantas == 3)
            switch (posicion)
            {
                case 0: return "LENTO";
                case 1: return "MEDIO";
                case 2: return "RÁPIDO";
            }

        if (cuantas == 2) return posicion == 0 ? "LENTO" : "RÁPIDO";

        return bpm > 0 ? $"{bpm:F0} BPM" : "";
    }

    static bool EsNumero(string t)
    {
        foreach (char c in t)
            if (c < '0' || c > '9') return false;
        return true;
    }
}
