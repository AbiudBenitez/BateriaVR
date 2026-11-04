using System;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// La pantalla en negro de la bienvenida y de la despedida.
///
/// EL *CUÁNDO* NO ESTÁ AQUÍ, ESTÁ EN `Fundido`. Esta clase solo pinta lo que esa aritmética
/// decide: cuánto negro hay en este fotograma y si el texto se lee. La separación es lo que
/// permite probar el calendario sin visor —`FundidoTests`— y deja aquí únicamente lo que de
/// verdad necesita una escena.
///
/// ES UNA ESFERA, NO UN POST-PROCESO NI UN CUADRADO. En URP un fundido por post-proceso cuesta
/// un volumen y un paso de render, y ninguno de los dos da negro puro. Un cuadrado delante de la
/// cara tampoco sirve: a la distancia a la que habría que ponerlo para tapar el campo de visión,
/// cada ojo le ve un borde distinto y se nota que es una cartulina. Una esfera alrededor de la
/// cabeza cuesta un `MeshRenderer` y tapa los dos ojos por construcción.
///
/// EL TEXTO CUELGA DE LA CORTINILLA, NO DEL MUNDO. La esfera se dibuja con `ZTest Always`, o sea
/// que tapa todo lo que haya detrás **incluido el rótulo del tutorial**. Un texto anclado al kit
/// quedaría debajo del negro y la despedida sería una pantalla muda. Vive dentro de la esfera y
/// se dibuja después que ella.
public sealed class Cortinilla : MonoBehaviour
{
    [SerializeField, Tooltip("La cámara del visor. La cortinilla cuelga de ella: tiene que " +
                             "seguir la cabeza, que es lo contrario de lo que hace el rótulo " +
                             "del tutorial.")]
    Camera camara;

    [SerializeField, Tooltip("Material unlit negro con alfa, ZWrite apagado y ZTest Always. " +
                             "ES UN ASSET Y NO SE CREA AQUÍ CON Shader.Find: un shader al que " +
                             "nada de la escena apunta no entra en el APK, y entonces esto " +
                             "funciona en el editor y devuelve null en el visor. Lo crea " +
                             "'Batería/Cablear cortinilla'.")]
    Material material;

    [SerializeField, Tooltip("Radio de la esfera, en metros. Tiene que quedar por delante del " +
                             "plano cercano de la cámara —si no, no se dibuja— y por detrás " +
                             "del texto.")]
    float radio = 0.35f;

    [SerializeField, Tooltip("Distancia del texto a los ojos, en metros. Que esté encima del " +
                             "negro lo decide la cola de dibujado, no esta distancia; lo que " +
                             "esta distancia decide es el tamaño aparente de la letra.")]
    float distanciaDelTexto = 0.25f;

    [SerializeField, Tooltip("Cuerpo de la letra. El rótulo del tutorial usa 0.60 a algo más " +
                             "de un metro; a 0.25 m el mismo tamaño aparente sale a 0.15, y " +
                             "aquí va algo más grande porque es lo único que hay en pantalla. " +
                             "Es el número que hay que volver a medir con el visor puesto.")]
    float tamanoDeLetra = 0.18f;

    [SerializeField] float segundosDeFundido = Fundido.FundidoPorOmision;
    [SerializeField] float segundosDeTexto = Fundido.TextoPorOmision;

    [SerializeField, Tooltip("NO DICE «BIENVENIDO». Si lo dijera, el tutorial lo repetiría tres " +
                             "segundos después en su primera frase y la primera impresión de la " +
                             "aplicación sería que se trabó.")]
    string bienvenida = "Batería virtual";

    [SerializeField] string despedida = "Hasta la próxima";

    Transform cortina;
    Renderer pintura;
    Material instancia;
    TMP_Text texto;

    Fundido fundido;
    float arranque;
    Action alAcabar;
    bool enMarcha;

    /// Si hay una cortinilla corriendo ahora mismo.
    public bool EnMarcha => enMarcha;

    void Awake()
    {
        if (camara == null) camara = Camera.main;
        if (camara == null)
        {
            // A LA TRAZA ADEMÁS DEL LOG: Debug.Log no llega a logcat en el Quest, y sin cámara
            // el síntoma sería «la aplicación arranca en negro y ahí se queda», que no se parece
            // a su causa.
            Traza.Anota("[Cortinilla] sin camara: no hay de donde colgar la esfera");
            Debug.LogError("[Cortinilla] No encuentro la cámara. Pasa 'Batería/Cablear " +
                           "cortinilla' para cablearla.", this);
            return;
        }

        Construir();
        Ocultar();
    }

    void Construir()
    {
        var go = new GameObject("Cortina");
        go.transform.SetParent(camara.transform, false);
        cortina = go.transform;

        var esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        esfera.name = "Negro";
        esfera.transform.SetParent(cortina, false);
        esfera.transform.localScale = Vector3.one * (radio * 2f);

        // EL COLISIONADOR SE VA. CreatePrimitive trae uno de regalo, y esto vive pegado a la
        // cabeza: una esfera de 35 cm con colisionador alrededor de la cara es un objeto más que
        // las baquetas pueden golpear, justo en el camino de todos los golpes.
        var choque = esfera.GetComponent<Collider>();
        if (choque != null) Destroy(choque);

        pintura = esfera.GetComponent<Renderer>();

        // UNA INSTANCIA, NO EL ASSET. Escribir el alfa sobre el material compartido lo deja
        // modificado en disco al salir del modo de juego en el editor: la cortinilla aparecería
        // medio opaca en la siguiente sesión sin que nadie hubiera tocado nada.
        var deBase = material != null ? material : DeEmergencia();
        if (deBase != null)
        {
            instancia = new Material(deBase);
            pintura.sharedMaterial = instancia;
        }

        // EL TEXTO DENTRO DE LA ESFERA. Encima del negro queda por la cola de dibujado, no por
        // estar más cerca; lo que se evita manteniéndolo dentro es la prueba de profundidad: el
        // texto usa la del propio TextMeshPro, y la esfera, que no escribe profundidad, no lo
        // protege de nada que caiga entre los dos. Se corrige en vez de quejarse, porque una
        // despedida con la letra 5 cm más cerca es mejor que una despedida recortada.
        float cerca = Mathf.Min(distanciaDelTexto, radio * 0.8f);
        if (!Mathf.Approximately(cerca, distanciaDelTexto))
            Traza.Anota($"[Cortinilla] texto a {distanciaDelTexto:F2} m con radio {radio:F2}: " +
                        $"lo acerco a {cerca:F2} para que no quede detras del negro");

        var letras = new GameObject("Texto");
        letras.transform.SetParent(cortina, false);
        letras.transform.localPosition = Vector3.forward * cerca;

        texto = letras.AddComponent<TextMeshPro>();
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontSize = tamanoDeLetra;
        texto.color = new Color(0.93f, 0.96f, 1.00f);
        texto.textWrappingMode = TextWrappingModes.NoWrap;

        // EL TEXTO VA DESPUÉS DE LA ESFERA, Y ESO LO DECIDE LA COLA. No la distancia: depender
        // de dos números que cualquiera puede cambiar en el inspector para que la despedida tenga
        // letra o no la tenga es pedir que algún día no la tenga.
        var suyo = texto.fontMaterial;
        if (suyo != null && instancia != null)
            suyo.renderQueue = instancia.renderQueue + 1;

        // Y SE INTENTA QUITARLE LA PRUEBA DE PROFUNDIDAD, sin contar con que funcione. El shader
        // de TextMeshPro la toma de `unity_GUIZTestMode`, que es una variable GLOBAL: ponerla
        // global se la cambiaría también al rótulo del tutorial y al marcador. Puesta sobre este
        // material puede que la lea y puede que no —la documentación no lo promete—, y si no la
        // lee, lo único que queda es un float sin usar. Lo que no se hace es tocar la global.
        if (suyo != null) suyo.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
    }

    /// Último recurso si nadie cableó el material. Deja aviso: en el visor puede no existir.
    Material DeEmergencia()
    {
        var sh = Shader.Find("Bateria/Cortinilla")
                 ?? Shader.Find("Universal Render Pipeline/Unlit")
                 ?? Shader.Find("Unlit/Color");
        if (sh == null)
        {
            Traza.Anota("[Cortinilla] sin material y sin shader: no hay fundido");
            return null;
        }

        Traza.Anota("[Cortinilla] sin material cableado; uso Shader.Find, que puede fallar en el visor");
        var mat = new Material(sh);
        mat.renderQueue = (int)RenderQueue.Overlay - 1;
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_ZTest")) mat.SetFloat("_ZTest", (float)CompareFunction.Always);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)CullMode.Off);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend"))
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        return mat;
    }

    /// La bienvenida: negro con el nombre y después aparece la escena.
    public void Abrir(Action alAcabar = null)
        => Arrancar(Fundido.Sentido.Abriendo, bienvenida, alAcabar);

    /// La despedida: se apaga la escena y después se lee el texto.
    ///
    /// EL VOLCADO NO VA AQUÍ. Quien llame a esto guarda lo que tenga que guardar ANTES, porque
    /// entre este fotograma y el `Quit()` hay más de dos segundos en los que Android puede matar
    /// el proceso, y sería justo en la salida limpia —la que más veces va a ocurrir— donde se
    /// perdería el registro.
    public void Cerrar(Action alAcabar = null)
        => Arrancar(Fundido.Sentido.Cerrando, despedida, alAcabar);

    void Arrancar(Fundido.Sentido sentido, string frase, Action aviso)
    {
        if (cortina == null)
        {
            // Sin esfera no hay cortinilla, pero el flujo tiene que seguir: si no, la aplicación
            // se queda en la bienvenida para siempre por un cableado que falta.
            Traza.Anota($"[Cortinilla] {sentido} sin esfera: sigo sin fundido");
            aviso?.Invoke();
            return;
        }

        fundido = new Fundido(sentido, segundosDeFundido, segundosDeTexto);
        arranque = Time.unscaledTime;
        alAcabar = aviso;
        enMarcha = true;

        cortina.gameObject.SetActive(true);
        if (texto != null) texto.text = frase ?? "";

        // EL PRIMER FOTOGRAMA SE PINTA YA. Esperar a Update deja ver un fotograma de la escena
        // antes de la bienvenida, que es precisamente lo que la bienvenida existe para tapar.
        Aplicar(0f);
    }

    void Update()
    {
        if (!enMarcha) return;

        // POR QUÉ `Time.unscaledTime` Y NO EL RELOJ DE AUDIO. La regla del proyecto —leer
        // `AudioSettings.dspTime` y nunca `Time`— es de todo lo que se compara contra la música:
        // un fundido no agenda nada ni se juzga en milisegundos. Y es `unscaled` a propósito: con
        // `timeScale` en cero la despedida no terminaría nunca y la aplicación no se cerraría.
        float t = Time.unscaledTime - arranque;
        Aplicar(t);

        if (!fundido.Termino(t)) return;

        enMarcha = false;

        // EN LA DESPEDIDA LA ESFERA SE QUEDA PUESTA. Esconderla aquí dejaría ver la escena otra
        // vez en los fotogramas que hay entre el final del texto y el cierre real del proceso.
        if (fundido.Alfa(t) <= 0f) Ocultar();

        var aviso = alAcabar;
        alAcabar = null;      // antes de llamar: el aviso puede cerrar la aplicación o volver aquí
        aviso?.Invoke();
    }

    void Aplicar(float t)
    {
        float alfa = fundido.Alfa(t);

        if (instancia != null)
        {
            var negro = new Color(0f, 0f, 0f, alfa);
            if (instancia.HasProperty("_BaseColor")) instancia.SetColor("_BaseColor", negro);
            if (instancia.HasProperty("_Color")) instancia.SetColor("_Color", negro);
        }
        if (pintura != null) pintura.enabled = alfa > 0f;

        if (texto != null) texto.gameObject.SetActive(fundido.TextoVisible(t));
    }

    void Ocultar()
    {
        if (cortina != null) cortina.gameObject.SetActive(false);
        if (texto != null) texto.gameObject.SetActive(false);
        if (pintura != null) pintura.enabled = false;
    }
}
