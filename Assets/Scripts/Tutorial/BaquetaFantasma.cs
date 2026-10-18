using System.Collections;
using UnityEngine;

/// Una baqueta translúcida que baja sobre un pad y lo golpea.
///
/// ENSEÑA LA ACCIÓN, NO EL OBJETIVO. Iluminar un pad dice «aquí»; una baqueta que baja y
/// golpea dice «haz esto». La diferencia la midió el propio tutorial: con solo el destello,
/// el paso del pulso costó tres intentos y treinta segundos sin lograrse, porque «sigue el
/// ritmo» es imposible de adivinar viendo un pad encenderse.
///
/// Se construye por código y no se pide como prefab: es un cilindro y una esfera, y pedir un
/// asset para eso añade un archivo que alguien tiene que mantener y que puede faltar.
public sealed class BaquetaFantasma : MonoBehaviour
{
    [SerializeField, Tooltip("Desde qué altura cae, en metros sobre el pad.")]
    float altura = 0.35f;

    [SerializeField, Tooltip("Cuánto tarda en bajar, en segundos. El golpe cae al final.")]
    float bajada = 0.45f;

    [SerializeField, Tooltip("Cuánto se queda apoyada tras golpear, antes de desvanecerse.")]
    float apoyo = 0.12f;

    [SerializeField] Color color = new Color(0.55f, 0.95f, 1.00f, 0.75f);

    [SerializeField, Tooltip("Largo y grosor de la baqueta, en metros.")]
    float largo = 0.30f;

    [SerializeField] float grosor = 0.014f;

    Transform raiz;
    Renderer[] partes;
    MaterialPropertyBlock bloque;
    static readonly int IdColor = Shader.PropertyToID("_BaseColor");
    static readonly int IdColorViejo = Shader.PropertyToID("_Color");

    void Awake()
    {
        bloque = new MaterialPropertyBlock();
        Construir();
        Mostrar(false);
    }

    void Construir()
    {
        var go = new GameObject("BaquetaFantasma");
        go.transform.SetParent(transform, false);
        raiz = go.transform;

        var palo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        palo.name = "Palo";
        palo.transform.SetParent(raiz, false);
        palo.transform.localScale = new Vector3(grosor, largo * 0.5f, grosor);
        palo.transform.localPosition = new Vector3(0f, largo * 0.5f, 0f);

        var punta = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        punta.name = "Punta";
        punta.transform.SetParent(raiz, false);
        punta.transform.localScale = Vector3.one * (grosor * 1.8f);

        var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(sh) { name = "Fantasma" };
        // Transparente: una baqueta opaca taparía el pad justo en el momento en que hay que
        // mirarlo, que es el contrario de lo que esta pieza viene a hacer.
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);   // 1 = Transparent
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.color = color;
        if (mat.HasProperty(IdColor)) mat.SetColor(IdColor, color);

        partes = new[] { palo.GetComponent<Renderer>(), punta.GetComponent<Renderer>() };
        foreach (var r in partes)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Object.DestroyImmediate(r.GetComponent<Collider>());
        }
    }

    void Mostrar(bool visible)
    {
        if (raiz != null) raiz.gameObject.SetActive(visible);
    }

    /// Baja sobre el pad y lo golpea. El golpe cae al final de la bajada.
    ///
    /// Devuelve cuánto dura toda la animación, para que quien la lanza sepa cuándo agendar el
    /// sonido: la baqueta tiene que TOCAR el pad en el mismo instante en que suena, o el
    /// usuario ve una cosa y oye otra.
    public float Duracion => bajada + apoyo;

    public IEnumerator Golpear(DrumPad pad)
    {
        if (pad == null || raiz == null) yield break;

        Vector3 destino = pad.Center + pad.Normal * (grosor * 0.9f);
        Vector3 arranque = destino + pad.Normal * altura;
        raiz.rotation = Quaternion.FromToRotation(Vector3.up, pad.Normal);
        Mostrar(true);

        float t = 0f;
        while (t < bajada)
        {
            t += Time.deltaTime;
            // Acelerando: una baqueta que baja a velocidad constante no se lee como un golpe,
            // se lee como un ascensor.
            float u = Mathf.Clamp01(t / bajada);
            raiz.position = Vector3.Lerp(arranque, destino, u * u);
            Tenir(1f);
            yield return null;
        }

        raiz.position = destino;

        float s = 0f;
        while (s < apoyo)
        {
            s += Time.deltaTime;
            Tenir(1f - Mathf.Clamp01(s / apoyo));
            yield return null;
        }

        Mostrar(false);
    }

    void Tenir(float alfa)
    {
        var c = color;
        c.a *= Mathf.Clamp01(alfa);
        foreach (var r in partes)
        {
            r.GetPropertyBlock(bloque);
            bloque.SetColor(IdColor, c);
            bloque.SetColor(IdColorViejo, c);
            r.SetPropertyBlock(bloque);
        }
    }
}
