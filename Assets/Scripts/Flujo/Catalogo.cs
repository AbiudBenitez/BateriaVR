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

    static bool EsNumero(string t)
    {
        foreach (char c in t)
            if (c < '0' || c > '9') return false;
        return true;
    }
}
