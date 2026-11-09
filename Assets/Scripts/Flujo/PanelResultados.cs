using TMPro;
using UnityEngine;

/// Pinta los resultados de la sesión.
///
/// El texto lo redacta TextoResultados, que es C# plano y está probado. Aquí solo se compone y
/// se coloca: así la redacción se verifica sin escena y este componente se queda sin nada que
/// pueda fallar en silencio.
public sealed class PanelResultados : MonoBehaviour
{
    [SerializeField, Tooltip("Dónde aparece. Se ancla al kit, no a la cámara: un panel pegado " +
                             "a la vista estorba en cuanto el jugador mira a otro lado.")]
    Transform ancla;

    [SerializeField, Tooltip("Respaldo para cuando no hay cámara: altura sobre el ancla.")]
    float altura = 0.75f;

    [SerializeField, Tooltip("A qué distancia del jugador se abre el panel, en metros.")]
    float distancia = Mirador.Distancia;

    [SerializeField] float desnivel = Mirador.Desnivel;

    [SerializeField, Tooltip("Cuerpo renderizado de la letra. El Indicador de pad está en " +
                             "0.200 y se validó en el visor como cómodo de leer.")]
    float tamano = 0.22f;

    [SerializeField] Color color = new Color(0.92f, 0.96f, 1.00f);

    TMP_Text texto;

    void Awake()
    {
        var go = new GameObject("TextoResultados");
        go.transform.SetParent(transform, false);

        texto = go.AddComponent<TextMeshPro>();
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontSize = tamano;
        texto.color = color;
        texto.textWrappingMode = TextWrappingModes.NoWrap;

        Mostrar(false);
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
        if (texto != null) texto.gameObject.SetActive(visible);
    }

    /// POR DELANTE DE DONDE MIRA EL JUGADOR, no sobre el ancla.
    ///
    /// ESTE PANEL TENÍA EL MISMO DEFECTO QUE EL DE INFORMACIÓN y nadie lo había reportado, que es
    /// lo que lo hace peor: se colocaba en `ancla.position + up * altura`, con el ancla en la
    /// raíz del kit, y esa raíz está en `Vector3.zero` —donde está el jugador—. El marcador
    /// aparecía sobre su propia cabeza a distancia horizontal cero, así que el giro que lo encara
    /// no tenía dirección válida y el texto se quedaba mirando al +Z del mundo: visto por detrás,
    /// o sea al espejo. Ver `Mirador`.
    ///
    /// NO SE REPORTÓ PORQUE NADIE LO LEYÓ, y eso es el problema: es la pantalla donde el jugador
    /// ve cuántas acertó, y la medida de éxito 8 pide que entienda su resultado. Una pantalla de
    /// resultados ilegible no se queja, simplemente no se usa.
    void Colocar()
    {
        var cam = Camera.main;
        if (cam != null)
        {
            texto.transform.position = Mirador.Donde(cam.transform.position,
                                                     cam.transform.forward, distancia, desnivel);
            texto.transform.rotation = Mirador.Encarando(texto.transform.position,
                                                         cam.transform.position);
            Traza.Anota($"resultados: panel a {distancia:F2} m de la camara");
            return;
        }

        Traza.Anota("resultados: sin camara; coloco el panel sobre el ancla");
        Vector3 origen = ancla != null ? ancla.position : transform.position;
        texto.transform.position = origen + Vector3.up * altura;
    }

    /// Compone y enseña el resultado de una sesión.
    public void Pintar(int acertadas, int totales, double precisionMs, double constanciaMs)
    {
        if (texto == null) return;

        Colocar();

        texto.text =
            $"{TextoResultados.Aciertos(acertadas, totales)}\n\n" +
            $"Precisión   ±{precisionMs:F0} ms   {TextoResultados.Precision(precisionMs)}\n" +
            $"Tu pulso    ±{constanciaMs:F0} ms   {TextoResultados.Constancia(constanciaMs)}";

        Mostrar(true);
    }
}
