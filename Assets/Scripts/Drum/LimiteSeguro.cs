using UnityEngine;

/// Dibuja el perímetro del espacio de interacción sobre el suelo.
///
/// Es la medida de éxito 10: que nadie reporte molestias atribuibles al uso. Un jugador que no
/// ve dónde acaba su espacio alarga el brazo más de lo cómodo o se desplaza sin darse cuenta,
/// y en realidad virtual no hay forma de notarlo hasta que se choca con algo.
///
/// El radio no se escribe a mano: se calcula del pad más lejano más un margen, de modo que si
/// el kit cambia de tamaño el límite lo sigue.
public sealed class LimiteSeguro : MonoBehaviour
{
    [SerializeField, Tooltip("Los pads del kit. El radio sale del más lejano.")]
    DrumPad[] pads;

    [SerializeField, Tooltip("Margen más allá del pad más lejano, en metros. Medio metro deja " +
                             "sitio para el brazo extendido sin invitar a caminar.")]
    float margen = 0.5f;

    [SerializeField, Tooltip("Altura del círculo sobre el suelo.")]
    float altura = 0.01f;

    [SerializeField, Min(16)] int segmentos = 64;
    [SerializeField] float grosor = 0.02f;
    [SerializeField] Color color = new Color(0.659f, 0.835f, 0.729f, 0.55f);

    void Awake()
    {
        // Los mismos huecos que TutorialRunner y DestelloPad, por el mismo motivo: al
        // reconstruir el kit o el menu, Unity deja las referencias perdidas en cero
        // conservando el tamano del array.
        if (pads != null)
        {
            int vivos = 0;
            for (int i = 0; i < pads.Length; i++)
                if (pads[i] != null) pads[vivos++] = pads[i];
            if (vivos != pads.Length) System.Array.Resize(ref pads, vivos);
        }

        if (pads == null || pads.Length == 0)
        {
            Debug.LogError($"[LimiteSeguro] '{name}' no tiene pads: no puede calcular el radio " +
                           "del espacio y no va a dibujar nada.", this);
            return;
        }

        float radio = 0f;
        foreach (var p in pads)
        {
            if (p == null) continue;
            var h = p.Center; h.y = 0f;                 // distancia en planta, no en el aire
            radio = Mathf.Max(radio, h.magnitude + p.Radius);
        }
        radio += margen;

        var lr = gameObject.GetComponent<LineRenderer>();
        if (lr == null) lr = gameObject.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.positionCount = segmentos;
        lr.widthMultiplier = grosor;
        lr.startColor = lr.endColor = color;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;

        var pts = new Vector3[segmentos];
        for (int i = 0; i < segmentos; i++)
        {
            float a = i * 2f * Mathf.PI / segmentos;
            pts[i] = new Vector3(Mathf.Cos(a) * radio, altura, Mathf.Sin(a) * radio);
        }
        lr.SetPositions(pts);

        Debug.Log($"[LimiteSeguro] Límite a {radio:F2} m del centro, calculado del pad más " +
                  $"lejano más {margen:F2} m de margen.", this);
    }
}
