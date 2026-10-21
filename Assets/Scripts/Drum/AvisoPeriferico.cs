using UnityEngine;

/// Ilumina el borde izquierdo o derecho de la visión cuando la pieza de la próxima nota queda
/// fuera del campo de visión.
///
/// EL PROBLEMA ES GEOMÉTRICO, no de gusto. El kit abarca 158 grados: el crash va a -79 y el tom
/// bajo a +79, mientras el visor da unos 48 a cada lado. Con la mirada en la tarola, las piezas
/// de los extremos están fuera de la vista por más de 30 grados, y su aro y su esfera están
/// contando para nadie.
///
/// El aviso no dice QUÉ pieza ni CUÁNDO: eso lo dicen el aro y la esfera en cuanto miras. Dice
/// "gira la cabeza hacia aquí", que es la única información útil estando ciego de ese lado.
///
/// SOLO GUIÑADA, SIN COMPONENTE VERTICAL. Las siete piezas caen entre -39 y -58 grados de
/// elevación, un reparto de 18 grados contra 158 de azimut: toda la discriminación es
/// horizontal. Y un canal vertical mediría sobre todo que el jugador tiene la cabeza bajada,
/// que es lo normal al tocar. La primera versión de este componente lo tenía, y encendía el
/// borde inferior de forma permanente: la tarola, la pieza más central del kit, está 57.7
/// grados por debajo del horizonte.
///
/// POR QUÉ NO PARPADEA NUNCA. En el borde de la visión está la periferia de la retina, que es
/// la parte sensible al titileo, y el riesgo de una modulación de luminancia crece con el ÁREA
/// y con la excentricidad: una banda de borde completo es justo el caso de área grande y
/// periférica. Además la fusión de parpadeo es más alta en la periferia que en la fóvea, así
/// que un pulso que se ve suave en el centro estroboscopia en el borde. Y cualquier capa que
/// pulsa, multiplicada por el movimiento de la cabeza, se lee como movimiento aparente, que es
/// vección. El pulso de 1.4 Hz de DestelloPad es inofensivo porque es pequeño, foveal y está en
/// el mundo; esta capa no es ninguna de las tres cosas.
///
/// De ahí las cuatro reglas que el componente garantiza por construcción: una subida, una
/// meseta y una bajada y nada más; un mínimo de tiempo encendido; un solo lado a la vez; y
/// ningún cambio de lado antes de que pase un tiempo. La medida de éxito 10 del proyecto es que
/// nadie reporte molestias atribuibles al uso.
public sealed class AvisoPeriferico : MonoBehaviour
{
    /// Los valores afinados, en un solo sitio, por el mismo motivo que en AroDeNota: cambiar
    /// un valor por defecto en C# no toca un componente ya serializado en la escena. El aro
    /// se perdió una sesión entera con el visor puesto por eso; este no va a repetirlo.
    public static class Afinado
    {
        /// Guiñada que enciende. 4 grados de margen sobre el tom alto y el bombo, a 39.
        public const float GradosEnciende = 43f;

        /// Guiñada que apaga. Los 6 grados de histéresis impiden el titileo en el umbral.
        public const float GradosApaga = 37f;

        /// 0.15 s en notarlo más girar 40-80 grados a unos 150 por segundo.
        public const float Anticipacion = 0.70f;

        /// Techo documentado. Las viñetas que se consideran cómodas viven entre 0.15 y 0.30.
        public const float AlfaMaximo = 0.22f;

        /// Por debajo de 0.08 s es un sobresalto, y un sobresalto se reporta.
        public const float Subida = 0.18f;

        /// Más lenta que la subida: forma estándar de una señal cómoda.
        public const float Bajada = 0.35f;

        public const float MinimoEncendido = 0.25f;
        public const float EsperaEntreLados = 0.60f;
    }

    [SerializeField, Tooltip("De aquí salen las notas pendientes y su instante.")]
    NoteSpawner spawner;

    [SerializeField, Tooltip("Los pads del kit. El aviso mira hacia dónde cae cada nota.")]
    DrumPad[] pads;

    [SerializeField, Tooltip("La cámara del jugador. En blanco toma Camera.main.")]
    Camera camara;

    [Header("Cuándo avisa")]
    [SerializeField, Range(10f, 80f),
     Tooltip("Guiñada a partir de la cual se enciende. 43 y no 48: una pieza centrada a 43 " +
             "tiene el borde de fuera ya cortado y solo se le ve el de dentro. Además deja 4 " +
             "grados de margen sobre el tom alto y el bombo, que están a 39, de modo que un " +
             "temblor de cabeza de dos grados no hace titilar el aviso de una pieza visible.")]
    float gradosEnciende = Afinado.GradosEnciende;

    [SerializeField, Range(5f, 80f),
     Tooltip("Guiñada por debajo de la cual se apaga. MÁS BAJA que la de encendido: los 6 " +
             "grados de histéresis son lo que impide que el aviso titile cuando la cabeza se " +
             "queda justo en el umbral.")]
    float gradosApaga = Afinado.GradosApaga;

    [SerializeField, Min(0.1f),
     Tooltip("Segundos antes de la nota en que empieza el aviso. Presupuesto: 0.15 s en " +
             "notarlo más 0.30-0.50 en girar 40-80 grados a unos 150 grados por segundo. Con " +
             "0.70 el jugador llega sobre el objetivo unos 0.25 s antes y coge el último 40 % " +
             "del aro. SI LLEGA TARDE SE SUBE ESTE VALOR, NUNCA LA OPACIDAD.")]
    float anticipacionSegundos = Afinado.Anticipacion;

    [Header("Cuánto se ve")]
    [SerializeField, Range(0f, 0.5f),
     Tooltip("Opacidad máxima. 0.22 es el techo documentado: las viñetas de daño que se " +
             "consideran cómodas viven entre 0.15 y 0.30 y son breves. No subir sin volver a " +
             "preguntar a usuarios.")]
    float alfaMaximo = Afinado.AlfaMaximo;

    [SerializeField, Tooltip("Color del aviso. NO ES ROJO a propósito: el rojo es la " +
                             "asociación de daño y además choca con el MISS. Cian desaturado, " +
                             "la familia del colorDemo de DestelloPad, que significa 'el " +
                             "sistema te está diciendo algo'. Poco saturado también evita el " +
                             "fleco cromático de las lentes, que pasados los 45 grados es " +
                             "fuerte.")]
    Color color = new Color(0.55f, 0.85f, 1.00f);

    [SerializeField, Min(0.02f), Tooltip("Segundos en subir de apagado a tope. Por debajo de " +
                                         "0.08 es un sobresalto, y un sobresalto se reporta.")]
    float subidaSegundos = Afinado.Subida;

    [SerializeField, Min(0.02f), Tooltip("Segundos en bajar. Más lenta que la subida: es la " +
                                         "forma estándar de una señal cómoda. Corre también " +
                                         "cuando el jugador gira y deja de cumplir el umbral, " +
                                         "de modo que nunca se corta de un fotograma a otro.")]
    float bajadaSegundos = Afinado.Bajada;

    [SerializeField, Min(0f), Tooltip("Mínimo que permanece encendido una vez encendido. Un " +
                                      "barrido deliberado de la cabeza a través del umbral no " +
                                      "debe producir un destello de menos de una décima.")]
    float minimoEncendido = Afinado.MinimoEncendido;

    [SerializeField, Min(0f), Tooltip("Tiempo que tiene que pasar para poder cambiar de lado. " +
                                      "Un crash y un tom bajo alternando a nota por pulso " +
                                      "modularían el campo entero a 1.33 Hz de izquierda a " +
                                      "derecha, que es la regla de no parpadear por otra vía.")]
    float esperaEntreLados = Afinado.EsperaEntreLados;

    [Header("Geometría")]
    [SerializeField, Tooltip("A qué distancia de los ojos van los paños, en metros. 1.2 y no " +
                             "pegado a la cara: un plano a disparidad cero se ve al infinito " +
                             "mientras el pad está a 0.9 m, y esa discrepancia entre vergencia " +
                             "y acomodación es incómoda.")]
    float distancia = 1.2f;

    [SerializeField, Range(0.03f, 0.4f),
     Tooltip("Ancho de la banda, en fracción del ancho de pantalla. El degradado va de opaco " +
             "en el borde a transparente hacia dentro: un rectángulo de borde duro se lee como " +
             "un objeto de interfaz y reclama la mirada, y un degradado se lee como 'algo por " +
             "ahí', que es lo que queremos.")]
    float anchoDeBanda = 0.12f;

    [SerializeField, Range(0f, 1f), Tooltip("Dónde empieza la banda en vertical, de abajo a " +
                                            "arriba. Las piezas están todas por debajo del " +
                                            "horizonte: un resplandor en el campo superior no " +
                                            "apunta a nada.")]
    float desdeAltura = 0.15f;

    [SerializeField, Range(0f, 1f)] float hastaAltura = 0.75f;

    enum Lado { Ninguno = -1, Izquierda = 0, Derecha = 1 }

    sealed class Pano
    {
        public Renderer Render;
        public MaterialPropertyBlock Bloque;
        public float Actual;
    }

    Pano[] panos;
    Lado activo = Lado.Ninguno;
    float encendidoDesde;
    float ultimoCambioDeLado = -999f;

    static readonly int IdColor = Shader.PropertyToID("_Color");
    static readonly int IdColorURP = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        // Las mismas ranuras vacías que el resto de consumidores de pads.
        if (pads != null)
        {
            int vivos = 0;
            for (int i = 0; i < pads.Length; i++)
                if (pads[i] != null) pads[vivos++] = pads[i];
            if (vivos != pads.Length) System.Array.Resize(ref pads, vivos);
        }

        if (camara == null) camara = Camera.main;
        if (camara == null)
        {
            Debug.LogError($"[AvisoPeriferico] '{name}' no encuentra la cámara. Sin saber a " +
                           "dónde mira el jugador no hay forma de decidir qué está fuera de " +
                           "su vista.", this);
            return;
        }
        if (spawner == null)
            Debug.LogError($"[AvisoPeriferico] '{name}' no tiene NoteSpawner: no habría " +
                           "ninguna nota que anticipar.", this);
        if (pads == null || pads.Length == 0)
            Debug.LogError($"[AvisoPeriferico] '{name}' no tiene pads.", this);

        // Si los umbrales se cruzan por un descuido en el inspector, la histéresis se
        // invertiría y el aviso titilaría exactamente en el caso que viene a evitar.
        if (gradosApaga >= gradosEnciende)
        {
            Debug.LogWarning($"[AvisoPeriferico] gradosApaga ({gradosApaga}) no es menor que " +
                             $"gradosEnciende ({gradosEnciende}). Sin histéresis el aviso " +
                             "titila en el umbral; se corrige a 6 grados por debajo.", this);
            gradosApaga = gradosEnciende - 6f;
        }

        // TODO lo que asigna memoria ocurre aquí.
        float medioAlto = distancia * Mathf.Tan(camara.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float medioAncho = medioAlto * Mathf.Max(1f, camara.aspect);

        var shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        // A la Traza por el mismo motivo que en AroDeNota: un shader que el APK no incluye
        // funciona en el editor y devuelve null en el visor, y Debug.Log no llega al Quest.
        if (shader == null)
            Traza.Anota("[AvisoPeriferico] sin shader transparente en el APK: no se ve nada");

        panos = new[]
        {
            Construir(Lado.Izquierda, -1f, medioAncho, medioAlto, shader),
            Construir(Lado.Derecha,    1f, medioAncho, medioAlto, shader),
        };
    }

    Pano Construir(Lado lado, float signo, float medioAncho, float medioAlto, Shader shader)
    {
        var go = new GameObject($"Aviso{lado}");
        go.transform.SetParent(camara.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, distancia);
        go.transform.localRotation = Quaternion.identity;

        float borde = signo * medioAncho;
        float dentro = signo * medioAncho * (1f - 2f * anchoDeBanda);
        float abajo = (2f * desdeAltura - 1f) * medioAlto;
        float arriba = (2f * hastaAltura - 1f) * medioAlto;

        // Cuatro vértices: el par de FUERA opaco y el par de DENTRO transparente. El degradado
        // va en los colores de vértice y no en una textura: un interpolador lineal da lo mismo
        // sin costar un muestreo por píxel ni memoria de textura.
        var v = new[]
        {
            new Vector3(borde,  arriba, 0f),
            new Vector3(borde,  abajo,  0f),
            new Vector3(dentro, abajo,  0f),
            new Vector3(dentro, arriba, 0f),
        };
        var opaco = new Color(1f, 1f, 1f, 1f);
        var claro = new Color(1f, 1f, 1f, 0f);

        var malla = new Mesh { name = $"Aviso{lado}" };
        malla.vertices = v;
        malla.colors = new[] { opaco, opaco, claro, claro };
        // Los dos sentidos de giro: el paño cuelga de la cámara y se ve por una sola cara,
        // pero cuál es esa cara depende del signo. Un paño del revés sería invisible sin
        // dejar rastro de por qué, que es el peor defecto posible.
        malla.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
        malla.RecalculateBounds();

        go.AddComponent<MeshFilter>().sharedMesh = malla;

        var mr = go.AddComponent<MeshRenderer>();
        if (shader != null) mr.sharedMaterial = new Material(shader);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        mr.enabled = false;

        return new Pano { Render = mr, Bloque = new MaterialPropertyBlock() };
    }

    void Update()
    {
        if (panos == null || camara == null) return;

        float ahora = Time.unscaledTime;
        Lado pedido = Elegir(out float urgencia);

        // Las tres garantías de no titilar, en orden.
        if (pedido != activo)
        {
            bool reciénEncendido = activo != Lado.Ninguno &&
                                   ahora - encendidoDesde < minimoEncendido;
            bool cambioDemasiadoPronto = pedido != Lado.Ninguno && activo != Lado.Ninguno &&
                                         ahora - ultimoCambioDeLado < esperaEntreLados;

            if (reciénEncendido || cambioDemasiadoPronto)
            {
                // Se queda donde estaba. El aro de la pieza termina el trabajo.
                pedido = activo;
                urgencia = 0f;              // y se va apagando con su bajada
            }
            else
            {
                if (pedido != Lado.Ninguno && activo != Lado.Ninguno)
                    ultimoCambioDeLado = ahora;
                if (pedido != Lado.Ninguno) encendidoDesde = ahora;
                activo = pedido;
            }
        }

        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < panos.Length; i++)
        {
            var p = panos[i];
            float objetivo = (Lado)i == activo ? urgencia : 0f;

            float paso = objetivo > p.Actual
                ? dt / Mathf.Max(0.02f, subidaSegundos)
                : dt / Mathf.Max(0.02f, bajadaSegundos);
            p.Actual = Mathf.MoveTowards(p.Actual, objetivo, paso);

            // Alfa cero sigue costando relleno: un paño transparente se dibuja igual.
            bool visible = p.Actual > 0.004f;
            if (p.Render.enabled != visible) p.Render.enabled = visible;
            if (!visible) continue;

            var c = color;
            c.a = p.Actual * alfaMaximo;
            // MaterialPropertyBlock y no material.color, igual que DestelloPad: tocar .color
            // instancia el material.
            p.Render.GetPropertyBlock(p.Bloque);
            p.Bloque.SetColor(IdColor, c);
            p.Bloque.SetColor(IdColorURP, c);
            p.Render.SetPropertyBlock(p.Bloque);
        }

        if (activo != Lado.Ninguno && panos[(int)activo].Actual <= 0.004f)
            activo = Lado.Ninguno;
    }

    /// Qué lado pide aviso y con cuánta fuerza. UN SOLO LADO: dos bordes encendidos a la vez
    /// son el patrón de visión de túnel, que produce malestar, y además destruyen la
    /// información de dirección, que es lo único que este aviso aporta.
    Lado Elegir(out float urgencia)
    {
        urgencia = 0f;
        var pend = spawner != null ? spawner.Pendientes : null;
        if (pend == null || pads == null) return Lado.Ninguno;

        // dspTime se lee UNA vez por frame, como en todo el proyecto.
        double ahora = AudioSettings.dspTime;
        var ojo = camara.transform;

        Lado elegido = Lado.Ninguno;
        double mejorFalta = double.MaxValue;
        float mejorGrados = 0f;

        for (int i = 0; i < pend.Length; i++)
        {
            if (pend[i].juzgada) continue;
            double falta = pend[i].tiempo - ahora;
            if (falta < 0.0 || falta > anticipacionSegundos) continue;

            var pad = PadDe(pend[i].pieza);
            if (pad == null) continue;

            float grados = GuinadaHacia(ojo, pad);
            float abs = Mathf.Abs(grados);
            var lado = grados < 0f ? Lado.Izquierda : Lado.Derecha;

            // El umbral depende de si ese lado ya está encendido: así una pieza que se queda
            // justo en la frontera no enciende y apaga el aviso en fotogramas alternos.
            float umbral = lado == activo ? gradosApaga : gradosEnciende;
            if (abs <= umbral) continue;

            // La más próxima en el tiempo; a igualdad, la que esté más fuera de la vista.
            bool mejor = falta < mejorFalta ||
                         (Mathf.Approximately((float)falta, (float)mejorFalta) && abs > mejorGrados);
            if (!mejor) continue;

            mejorFalta = falta;
            mejorGrados = abs;
            elegido = lado;
            // 0 al entrar en la ventana, 1 en el instante de la nota, y más fuerte cuanto más
            // lejos del centro: una pieza al borde necesita menos empujón que una a la espalda.
            float fuera = Mathf.Clamp01((abs - gradosApaga) / 30f);
            urgencia = (1f - (float)(falta / anticipacionSegundos)) * Mathf.Lerp(0.45f, 1f, fuera);
        }

        return elegido;
    }

    /// Guiñada con signo hacia el pad, en grados, alrededor del eje vertical de la cabeza.
    ///
    /// SE APLANA LA DIRECCIÓN ANTES DE MEDIR. Un Vector3.Angle entre la mirada y el pad daría
    /// el ángulo en tres dimensiones, y como las piezas están entre 39 y 58 grados por debajo
    /// del horizonte, la tarola —la más central del kit— saldría a 57.7 grados y encendería el
    /// aviso permanentemente. Lo que interesa es solo a qué lado hay que girar.
    public static float GuinadaHacia(Transform ojo, DrumPad pad)
    {
        var dir = pad.Center - ojo.position;
        var plana = Vector3.ProjectOnPlane(dir, ojo.up);
        if (plana.sqrMagnitude < 1e-8f) return 0f;
        // La mirada NO hace falta proyectarla: en una base ortonormal forward ya es
        // perpendicular a up, así que proyectarla sobre el plano de up la deja igual.
        return Vector3.SignedAngle(ojo.forward, plana, ojo.up);
    }

    DrumPad PadDe(DrumKitPiece pieza)
    {
        if (pieza == null || pads == null) return null;
        for (int i = 0; i < pads.Length; i++)
            if (pads[i] != null && pads[i].Pieza == pieza) return pads[i];
        return null;
    }

    /// Para el cableador de editor y para las pruebas.
    public void Asignar(NoteSpawner spawner, DrumPad[] pads, Camera camara)
    {
        this.spawner = spawner;
        this.pads = pads;
        this.camara = camara;
    }
}
