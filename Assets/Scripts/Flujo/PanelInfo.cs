using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// La pantalla de información: qué es esto, de quién es y bajo qué licencias.
///
/// ES LA OBLIGACIÓN DE LA LICENCIA, NO UN ADORNO. El entorno trae tres modelos CC BY, el kit de
/// percusión es CC BY-SA 3.0 y la música es CC BY 4.0: las tres exigen atribución al DISTRIBUIR,
/// y meter los archivos en un APK es distribuirlos. Hasta ahora la atribución vivía solo en dos
/// `.txt` del repositorio, que nadie que use la aplicación va a abrir.
///
/// EL TEXTO SE LEE DE LOS ARCHIVOS, NO SE COPIA AQUÍ. Ver `TextoInfo`: dos listas de licencias
/// se desincronizan, y la que queda mal es la que incumple.
///
/// Y SE LEE COMO `TextAsset` REFERENCIADO, NO CON `File.ReadAllText`. Un `.txt` suelto dentro de
/// `Assets/` no llega al APK si nada lo referencia: `File.ReadAllText` lo encontraría en la Mac y
/// devolvería nada en el visor, así que el panel saldría vacío precisamente en el único sitio
/// donde la atribución tiene que verse. Referenciado, Unity lo mete en la build —un `.txt` dentro
/// de `Assets/` ya se importa como `TextAsset`, no hay que convertir nada.
public sealed class PanelInfo : MonoBehaviour
{
    [SerializeField, Tooltip("Dónde aparece. Se ancla al kit, no a la cámara: un panel pegado " +
                             "a la vista estorba en cuanto el jugador mira a otro lado.")]
    Transform ancla;

    [SerializeField, Tooltip("Respaldo para cuando no hay cámara: altura sobre el ancla.")]
    float altura = 0.80f;

    // LA DISTANCIA YA NO ES UN CAMPO: SALE DEL ALTO DEL BLOQUE. Era 1.2 m escrito a mano, y a esa
    // distancia un bloque de 1.15 m baja hasta 31° por debajo de la mirada, donde está la fila de
    // pads del menú. Ver `Mirador.DistanciaQueDespeja` y el cálculo en `Awake`.

    [SerializeField, Tooltip("Cuánto por debajo de la línea de los ojos. Leer con la barbilla " +
                             "levantada cansa en segundos, y con un visor puesto pesa de verdad.")]
    float desnivel = Mirador.Desnivel;

    [SerializeField, Tooltip("Cuerpo de la letra. En TMP 3D el cuerpo renderizado en metros es " +
                             "este número por 0.1, así que 0.26 son letras de 2.6 cm vistas a " +
                             "1.2 m. Estaba en 0.10 -1 cm- y se reportó como 'muy pequeño': era " +
                             "la mitad del Indicador de pad golpeado, que es el único cuerpo " +
                             "validado en el visor, y eso está MÁS LEJOS. El ancho de la " +
                             "columna sale de aquí; no se pone aparte.")]
    float cuerpo = 0.26f;

    [SerializeField, Tooltip("Caracteres por línea. Decide el ancho del panel, que se calcula " +
                             "desde el cuerpo de la letra. Sesenta es lo que se lee de una " +
                             "pasada sin barrer la cabeza; con el cuerpo de arriba son 78 cm " +
                             "de columna, unos 33 grados a la distancia de lectura.")]
    int caracteresPorLinea = 60;

    [SerializeField] Color color = new Color(0.92f, 0.96f, 1.00f);

    // QUÉ ES ESTO Y PARA QUÉ SIRVE YA NO SON CAMPOS DE LA ESCENA. Eran dos `string`
    // serializados, y por eso afirmaron durante meses un enfoque que el equipo ya había
    // retirado: lo que la aplicación dice de sí misma no sale en ningún diff si vive dentro del
    // `.unity`. Ahora viven en `TextoInfo`, con una prueba que busca las palabras del marco
    // viejo. Ver `TextoInfo.QueEs`.

    [SerializeField, Tooltip("De quién es. Si el equipo quiere sus nombres aquí, van en este " +
                             "campo: no se inventan desde el código. ESTE SÍ SIGUE EN LA " +
                             "ESCENA, porque son nombres de personas y los decide el equipo, " +
                             "no el código.")]
    string quien = "Proyecto académico · UANL FIME\nAdministración de Proyectos de Software";

    [SerializeField, Tooltip("Los ATRIBUCION.txt del proyecto. ES UN ARRAY porque hay más de " +
                             "uno, y una prueba recorre el proyecto exigiendo que todos estén " +
                             "aquí: el día que entre un paquete nuevo con su atribución, la " +
                             "prueba lo pide en vez de que la pantalla quede incompleta sin " +
                             "que nadie lo note.")]
    TextAsset[] atribuciones;

    TMP_Text texto;

    /// A qué distancia se abre. Se calcula en `Awake` a partir de lo que mide el texto.
    float distancia = Mirador.Distancia;

    void Awake()
    {
        if (atribuciones == null || atribuciones.Length == 0)
        {
            // A LA TRAZA ADEMÁS DEL LOG: en el visor, Debug.Log no llega a ninguna parte, y el
            // síntoma de esto -un panel sin licencias- es justo el que no se puede permitir.
            Traza.Anota("[PanelInfo] sin archivos de atribucion: la pantalla sale incompleta");
            Debug.LogError("[PanelInfo] No tiene archivos de atribución. La pantalla de " +
                           "información es la obligación de la licencia: sin ellos no cumple. " +
                           "Pasa 'Batería/Construir menú'.", this);
        }

        var go = new GameObject("TextoInfo");
        go.transform.SetParent(transform, false);

        texto = go.AddComponent<TextMeshPro>();
        texto.fontSize = cuerpo;
        texto.color = color;

        // EL TEXTO A LA IZQUIERDA, EL BLOQUE CENTRADO. Son dos cosas distintas y conviene no
        // confundirlas, porque confundirlas ya costó dos intentos fallidos: la alineación dice
        // dónde empieza cada renglón DENTRO del rect, y lo que estaba mal era el tamaño del
        // rect. Un párrafo centrado renglón a renglón se lee peor, así que el texto se queda a
        // la izquierda; lo que centra el bloque es que el rect mida lo que mide el texto, unas
        // líneas más abajo.
        //
        // Vertical al medio y no arriba: el panel se abre a la altura de la mirada, así que el
        // texto tiene que crecer hacia los dos lados desde ahí y no colgar hacia abajo.
        texto.alignment = TextAlignmentOptions.Left;
        texto.horizontalAlignment = HorizontalAlignmentOptions.Left;
        texto.verticalAlignment = VerticalAlignmentOptions.Middle;

        // AQUÍ SÍ SE PARTEN LAS LÍNEAS, al contrario que en el rótulo y el marcador. Esos dicen
        // tres palabras y partirlas los deja raros; esto son párrafos, y sin ancho una línea de
        // atribución se iría más allá del campo de visión.
        texto.textWrappingMode = TextWrappingModes.Normal;

        // EL RECT SALE DEL CUERPO DE LA LETRA, Y AQUÍ ESTÁ EL ARREGLO DE «MUY A LA IZQUIERDA».
        //
        // Antes eran dos números escritos a mano —ancho 1.2, alto 1.6— junto a un comentario que
        // decía «salen unos 60 caracteres por línea». Con el cuerpo que acabó puesto caben 240:
        // ninguna línea de la atribución llegaba al borde, así que TMP no ajustaba nada y el
        // bloque, alineado a la izquierda, se quedaba pegado al borde izquierdo de un rect
        // cuatro veces más ancho que el texto. Una línea de 40 caracteres empezaba 60 cm a la
        // izquierda de donde mira el jugador: 25 grados. Eso es lo que se vio de lado, y por eso
        // cambiar la alineación no lo arregló. Ver `MedidaDeTexto`.
        //
        // El alto se cuenta sobre el texto COMPUESTO, no se estima: la atribución crece cada vez
        // que entra un paquete nuevo, y un bloque centrado dentro de un rect más bajo que él se
        // desborda por abajo sin avisar.
        string composicion = Componer();
        int renglones = MedidaDeTexto.RenglonesQueOcupa(composicion, caracteresPorLinea);
        float alto = MedidaDeTexto.AltoDeBloque(cuerpo, renglones + 1);   // un renglón de holgura

        texto.rectTransform.sizeDelta = new Vector2(
            MedidaDeTexto.AnchoDeColumna(cuerpo, caracteresPorLinea), alto);
        texto.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        texto.text = composicion;

        // Y LA DISTANCIA TAMBIÉN SALE DE LA MEDIDA, por lo mismo que el ancho.
        //
        // Con 36 renglones el bloque mide 1.15 m: centrado 0.15 m bajo la mirada, su borde
        // inferior cae 0.73 m, que a los 1.2 m de antes son 31° por debajo de donde se mira. Ahí
        // está la fila de pads del menú, y eso es lo que se reportó: «el pad de menú tapaba un
        // poco la info de hasta abajo». Alejarlo reparte esa caída sobre más distancia.
        distancia = Mirador.DistanciaQueDespeja(alto, desnivel);

        // EL TECHO ES LA LEGIBILIDAD, NO EL ESTORBO. Alejar la letra la hace más pequeña en
        // ángulo, y por debajo del ángulo del Indicador se estaría repitiendo el defecto que esta
        // pantalla acaba de cerrar: «muy pequeño». Si hiciera falta ir más lejos que eso, la
        // respuesta no es la distancia, es paginar (ver docs/PENDIENTE.md).
        float techo = MedidaDeTexto.DistanciaMaximaLegible(cuerpo);
        if (distancia > techo)
        {
            Traza.Anota($"info: haria falta abrirlo a {distancia:F2} m para despejar los pads, " +
                        $"pero a mas de {techo:F2} m la letra baja del angulo validado. " +
                        $"Queda a {techo:F2} y toca paginar");
            Debug.LogWarning($"[PanelInfo] El texto no cabe por encima de los pads sin encoger " +
                             $"la letra: pide {distancia:F2} m y el techo legible es " +
                             $"{techo:F2} m con cuerpo {cuerpo:F2}. La salida es paginar, no " +
                             "alejarlo ni subir el cuerpo.", this);
            distancia = techo;
        }

        Traza.Anota($"info: {renglones} renglones, cuerpo {cuerpo:F2}, " +
                    $"columna de {caracteresPorLinea} caracteres, " +
                    $"bloque de {alto:F2} m a {distancia:F2} m");
        Mostrar(false);
    }

    /// El texto entero. Público para que se pueda comprobar lo que saldría sin abrir el panel.
    public string Componer()
    {
        return TextoInfo.Panel(TextoInfo.QueEs, quien, TextoInfo.ParaQue,
                               TextoInfo.Creditos(Contenidos()));
    }

    IEnumerable<string> Contenidos()
    {
        if (atribuciones == null) yield break;
        foreach (var a in atribuciones)
            if (a != null) yield return a.text;
    }

    void LateUpdate()
    {
        if (texto == null || !texto.gameObject.activeSelf) return;

        var cam = Camera.main;
        if (cam == null) return;

        texto.transform.rotation = Mirador.Encarando(texto.transform.position,
                                                     cam.transform.position);
    }

    public void Mostrar(bool visible)
    {
        if (texto == null) return;
        if (visible) Colocar();
        texto.gameObject.SetActive(visible);
    }

    /// POR DELANTE DE DONDE MIRA EL JUGADOR, no sobre el ancla.
    ///
    /// Antes se colocaba en `ancla.position + up * altura`, con el ancla en la raíz del kit. Esa
    /// raíz está en `Vector3.zero`, que es donde está el jugador: el panel aparecía sobre su
    /// propia cabeza, a distancia horizontal cero, y de ahí salían las dos cosas que se
    /// reportaron —«de lado» y «volteado»—. Ver `Mirador`.
    ///
    /// SE COLOCA UNA VEZ, AL ABRIRSE, y después se queda quieto en el mundo. Un panel que
    /// persiguiera la cabeza no se puede dejar de mirar, y leer veinte líneas de atribución
    /// obliga a mover los ojos: lo que tiene que estar quieto es el texto.
    ///
    /// El ancla se conserva como respaldo para cuando no hay cámara —en una prueba, o si alguien
    /// quita la etiqueta MainCamera—: ahí no hay mirada que consultar, pero un panel en el suelo
    /// sigue siendo mejor que ninguno.
    void Colocar()
    {
        var cam = Camera.main;
        if (cam != null)
        {
            texto.transform.position = Mirador.Donde(cam.transform.position,
                                                     cam.transform.forward, distancia, desnivel);
            texto.transform.rotation = Mirador.Encarando(texto.transform.position,
                                                         cam.transform.position);
            Traza.Anota($"info: panel a {distancia:F2} m de la camara");
            return;
        }

        Traza.Anota("info: sin camara; coloco el panel sobre el ancla");
        Vector3 origen = ancla != null ? ancla.position : transform.position;
        texto.transform.position = origen + Vector3.up * altura;
    }
}
