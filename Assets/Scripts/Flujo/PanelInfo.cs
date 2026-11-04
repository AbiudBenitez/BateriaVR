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

    [SerializeField] float altura = 0.80f;

    [SerializeField, Tooltip("Cuerpo de la letra. Más pequeño que el del marcador porque aquí " +
                             "hay párrafos y no cifras, y más grande que el de un documento " +
                             "porque texto pequeño en un visor no se lee: se adivina.")]
    float tamano = 0.10f;

    [SerializeField, Tooltip("Ancho del panel en metros. Con el cuerpo de letra de arriba sale " +
                             "a unos 60 caracteres por línea, que es lo que se lee de una " +
                             "pasada sin mover la cabeza.")]
    float ancho = 1.2f;

    [SerializeField] Color color = new Color(0.92f, 0.96f, 1.00f);

    [SerializeField, Tooltip("Qué es el programa.")]
    string queEs = "BATERÍA VIRTUAL\n" +
                   "Simulación de batería en realidad virtual con enfoque terapéutico.";

    [SerializeField, Tooltip("De quién es. Si el equipo quiere sus nombres aquí, van en este " +
                             "campo: no se inventan desde el código.")]
    string quien = "Proyecto académico · UANL FIME\nAdministración de Proyectos de Software";

    [SerializeField, Tooltip("Para qué sirve.")]
    string paraQue = "PARA QUÉ SIRVE\n" +
                     "Ejercita coordinación óculo-manual y rango de alcance. Las piezas más " +
                     "tocadas quedan cerca y los acentos lejos, así que el terapeuta gradúa la " +
                     "dificultad acercando o alejando piezas.";

    [SerializeField, Tooltip("Los ATRIBUCION.txt del proyecto. ES UN ARRAY porque hay más de " +
                             "uno, y una prueba recorre el proyecto exigiendo que todos estén " +
                             "aquí: el día que entre un paquete nuevo con su atribución, la " +
                             "prueba lo pide en vez de que la pantalla quede incompleta sin " +
                             "que nadie lo note.")]
    TextAsset[] atribuciones;

    TMP_Text texto;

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
        texto.alignment = TextAlignmentOptions.TopLeft;
        texto.fontSize = tamano;
        texto.color = color;

        // AQUÍ SÍ SE PARTEN LAS LÍNEAS, al contrario que en el rótulo y el marcador. Esos dicen
        // tres palabras y partirlas los deja raros; esto son párrafos, y sin ancho una línea de
        // atribución se iría más allá del campo de visión.
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.rectTransform.sizeDelta = new Vector2(ancho, 1f);

        texto.text = Componer();
        Mostrar(false);
    }

    /// El texto entero. Público para que se pueda comprobar lo que saldría sin abrir el panel.
    public string Componer()
    {
        return TextoInfo.Panel(queEs, quien, paraQue, TextoInfo.Creditos(Contenidos()));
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

        // Gira solo en horizontal, igual que el marcador y el rótulo: inclinarlo para seguir la
        // cabeza lo deja torcido en cuanto el jugador mira hacia abajo.
        Vector3 d = texto.transform.position - cam.transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.0001f)
            texto.transform.rotation = Quaternion.LookRotation(d, Vector3.up);
    }

    public void Mostrar(bool visible)
    {
        if (texto == null) return;

        if (visible)
        {
            Vector3 origen = ancla != null ? ancla.position : transform.position;
            texto.transform.position = origen + Vector3.up * altura;
        }
        texto.gameObject.SetActive(visible);
    }
}
