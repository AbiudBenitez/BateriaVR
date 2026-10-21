using UnityEngine;

/// Un aro por pad que se cierra sobre el borde a medida que llega su nota, y que al resolverse
/// se pinta del color del veredicto.
///
/// POR QUÉ, SIENDO QUE YA CAE UNA ESFERA. La esfera dice CUÁNDO pero vive 1.2 m por encima del
/// pad, así que para leerla hay que mirar arriba y para golpear hay que mirar abajo. En un kit
/// que abarca 158 grados de arco eso es alternar entre dos sitios con la cabeza. El aro pone la
/// misma cuenta atrás EN el blanco: se lee sin dejar de mirar donde se va a pegar.
///
/// Y el veredicto en el borde cierra un hueco distinto. JudgePopup escribe PERFECT sobre el
/// pad, y el texto del bombo cae justo donde está el pad de encima. Un color en el aro no
/// puede taparle nada a nadie, porque ocupa el sitio que el pad ya ocupaba.
///
/// NO SE LLAMA HitRing: ese nombre ya es el historial circular de golpes, que no tiene nada que
/// ver con un aro en el espacio.
public sealed class AroDeNota : MonoBehaviour
{
    [SerializeField, Tooltip("De aquí salen las notas pendientes y su instante.")]
    NoteSpawner spawner;

    [SerializeField, Tooltip("Los pads que llevan aro, uno por pieza.")]
    DrumPad[] pads;

    [Header("Cuenta atrás")]
    [SerializeField, Tooltip("Radio del que parte el aro, en radios del pad. Al llegar el " +
                             "momento vale RadioFinal.")]
    float radioInicial = 2.6f;

    [SerializeField, Tooltip("Radio al que se cierra, en radios del pad. 1.07 es el borde del " +
                             "aro que PadVisual ya dibuja, así que el aro de la nota aterriza " +
                             "exactamente encima y no a medio pad.")]
    float radioFinal = 1.07f;

    [SerializeField, Min(0f), Tooltip("Segundos de cuenta atrás. En 0 toma la anticipación " +
                                      "del spawner, de modo que el aro y la esfera que cae " +
                                      "cuentan lo mismo y no se contradicen.")]
    float anticipacionSegundos;

    [SerializeField, Tooltip("Color del aro mientras cuenta. Frío a propósito: los tres " +
                             "veredictos son cálidos, así que esperar y haber resuelto no se " +
                             "confunden ni de reojo.")]
    Color colorEspera = new Color(0.62f, 0.80f, 0.95f);

    [SerializeField, Range(0f, 1f), Tooltip("Opacidad del aro al empezar la cuenta.")]
    float alfaInicial = 0.15f;

    [SerializeField, Range(0f, 1f), Tooltip("Opacidad al llegar el momento del golpe.")]
    float alfaFinal = 0.95f;

    [Header("Veredicto")]
    [SerializeField] Color colorPerfect = new Color(0.40f, 0.85f, 0.55f);
    [SerializeField] Color colorGood    = new Color(0.96f, 0.70f, 0.51f);
    [SerializeField] Color colorMiss    = new Color(0.90f, 0.45f, 0.45f);

    [SerializeField, Tooltip("Segundos que dura el borde pintado del veredicto.")]
    float duracionVeredicto = 0.35f;

    [Header("Trazo")]
    [SerializeField, Min(12), Tooltip("Segmentos del círculo. 48 ya no se ve poligonal a 50 cm.")]
    int segmentos = 48;

    [SerializeField, Tooltip("Grosor del trazo, en metros.")]
    float grosor = 0.012f;

    [SerializeField, Tooltip("A cuánto flota sobre el plano del pad, en metros. Sin esto el " +
                             "aro y la piel del pad quedan en el mismo plano y compiten por " +
                             "el z-buffer: el trazo aparece y desaparece a trozos según el " +
                             "ángulo de la cabeza.")]
    float altura = 0.012f;

    sealed class Aro
    {
        public DrumPad Pad;
        public LineRenderer Linea;
        public int Cursor;                  // por dónde va este pad en las notas pendientes
        public float RestanteVeredicto;
        public Color ColorVeredicto;
    }

    Aro[] aros;
    Vector2[] circulo;                      // círculo unitario, calculado una vez
    Vector3[] puntos;                       // buffer de escritura, se reutiliza cada frame
    NoteMatcher.Pendiente[] ultimasPendientes;

    void Awake()
    {
        // Las mismas ranuras vacías que TutorialRunner, DestelloPad y LimiteSeguro: al
        // reconstruir el kit, Unity deja las referencias perdidas en cero sin encoger el array.
        if (pads != null)
        {
            int vivos = 0;
            for (int i = 0; i < pads.Length; i++)
                if (pads[i] != null) pads[vivos++] = pads[i];
            if (vivos != pads.Length) System.Array.Resize(ref pads, vivos);
        }

        if (spawner == null)
            Debug.LogError($"[AroDeNota] '{name}' no tiene NoteSpawner: no sabría cuándo " +
                           "empezar ninguna cuenta atrás.", this);

        if (pads == null || pads.Length == 0)
        {
            Debug.LogError($"[AroDeNota] '{name}' no tiene pads: no habría ningún aro.", this);
            return;
        }

        // TODO lo que asigna memoria ocurre aquí. En el camino del golpe no puede haber ni una
        // asignación: un tirón del recolector cuesta fotogramas, y los fotogramas son latencia.
        circulo = new Vector2[segmentos];
        for (int i = 0; i < segmentos; i++)
        {
            float a = i * 2f * Mathf.PI / segmentos;
            circulo[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }
        puntos = new Vector3[segmentos];

        // Un material compartido por todos los aros. El color va en el LineRenderer, que es
        // propiedad del componente y no del material, así que siete aros de siete colores
        // distintos no obligan a siete materiales.
        var shader = Shader.Find("Sprites/Default");
        var material = shader != null ? new Material(shader) : null;

        aros = new Aro[pads.Length];
        for (int i = 0; i < pads.Length; i++)
        {
            var go = new GameObject("AroDeNota");
            go.transform.SetParent(pads[i].transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;       // sigue al pad si el calibrador mueve el kit
            lr.loop = true;
            lr.positionCount = segmentos;
            lr.widthMultiplier = grosor;
            lr.numCapVertices = 0;
            lr.numCornerVertices = 0;
            // Alineado a la vista, como el circulo de LimiteSeguro: un trazo de 1.2 cm
            // tumbado en el plano del pad se ve de canto en cuanto bajas la cabeza, y de canto
            // no se ve. Mirando a la camara se lee desde cualquier angulo.
            lr.alignment = LineAlignment.View;
            // El grosor NO cambia mientras el aro se cierra: un aro que adelgaza al acercarse
            // se leeria como que se esta apagando, justo cuando mas dice.
            if (material != null) lr.material = material;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;

            aros[i] = new Aro { Pad = pads[i], Linea = lr };
        }
    }

    /// Pinta el borde del pad con el color del veredicto. Lo llama el marcador, que es quien
    /// juzga: dos componentes decidiendo por separado qué es un Miss acabarían discrepando.
    public void Veredicto(DrumKitPiece pieza, HitJudge.Veredicto v)
    {
        if (aros == null || pieza == null) return;
        for (int i = 0; i < aros.Length; i++)
        {
            if (aros[i].Pad == null || aros[i].Pad.Pieza != pieza) continue;
            aros[i].RestanteVeredicto = duracionVeredicto;
            aros[i].ColorVeredicto = v == HitJudge.Veredicto.Perfect ? colorPerfect
                                   : v == HitJudge.Veredicto.Good    ? colorGood
                                                                     : colorMiss;
            return;
        }
    }

    void Update()
    {
        if (aros == null || spawner == null) return;

        var pend = spawner.Pendientes;

        // Partida nueva: el spawner reserva otro arreglo en cada Comenzar(), así que comparar
        // la referencia basta para saber que los cursores miran a notas que ya no existen.
        if (!ReferenceEquals(pend, ultimasPendientes))
        {
            ultimasPendientes = pend;
            for (int i = 0; i < aros.Length; i++) aros[i].Cursor = 0;
        }

        float cuenta = anticipacionSegundos > 0f
            ? anticipacionSegundos
            : spawner.AnticipacionSegundos;

        // dspTime se lee UNA vez por frame, como en todo el proyecto.
        double ahora = AudioSettings.dspTime;
        float dt = Time.deltaTime;

        for (int i = 0; i < aros.Length; i++)
        {
            var a = aros[i];
            if (a.Pad == null) continue;

            // El veredicto manda sobre la cuenta atrás: lo último que pasó es lo que importa.
            if (a.RestanteVeredicto > 0f)
            {
                a.RestanteVeredicto -= dt;
                float k = Mathf.Clamp01(a.RestanteVeredicto / Mathf.Max(0.01f, duracionVeredicto));
                var c = a.ColorVeredicto;
                c.a = k * k;                // se mantiene vivo y se va de golpe al final
                Dibujar(a, a.Pad.Radius * radioFinal, c);
                continue;
            }

            double instante = ProximaNota(a.Pad.Pieza, ref a.Cursor, pend, ahora, cuenta);
            if (instante < 0.0) { a.Linea.enabled = false; continue; }

            // t va de 1 cuando aparece a 0 en el momento del golpe. Lineal, como el círculo de
            // aproximación de osu: un aro con aceleración obliga a aprender la curva antes de
            // poder leer el instante, y lo que se mide aquí es el ritmo, no la curva.
            float t = Mathf.Clamp01((float)((instante - ahora) / cuenta));
            float radios = Mathf.Lerp(radioFinal, radioInicial, t);
            var color = colorEspera;
            color.a = Mathf.Lerp(alfaFinal, alfaInicial, t);
            Dibujar(a, a.Pad.Radius * radios, color);
        }
    }

    /// Instante de la siguiente nota de este pad dentro de la cuenta atrás, o -1 si no hay.
    ///
    /// El cursor sólo avanza. Las notas vienen ordenadas por tiempo, de modo que una vez
    /// pasada una nota -o descartada por ser de otra pieza- no hay que volver a mirarla:
    /// recorrer las 128 pendientes por pad y por frame serían 896 comparaciones para
    /// averiguar algo que un índice ya sabe.
    /// Cuánto se sigue mostrando el aro después del instante de la nota: la ventana de Miss,
    /// que es el plazo que el marcador se da para resolverla.
    const double ToleranciaSegundos = HitJudge.VentanaGoodMs / 1000.0;

    public static double ProximaNota(DrumKitPiece pieza, ref int cursor,
                                     NoteMatcher.Pendiente[] pend, double ahora, float cuenta)
    {
        if (pend == null || pieza == null) return -1.0;

        while (cursor < pend.Length)
        {
            ref var p = ref pend[cursor];
            if (p.pieza != pieza) { cursor++; continue; }
            // El cursor NO pasa de largo en el instante exacto. Si lo hiciera, el aro se
            // apagaria al llegar el momento y volveria a encenderse con el color del
            // veredicto hasta 60 ms despues: cuatro fotogramas en blanco justo en el golpe.
            // Se mantiene cerrado hasta que el marcador resuelva la nota o expire la ventana.
            if (p.juzgada || p.tiempo < ahora - ToleranciaSegundos) { cursor++; continue; }
            return p.tiempo - ahora <= cuenta ? p.tiempo : -1.0;
        }
        return -1.0;
    }

    void Dibujar(Aro a, float radio, Color color)
    {
        for (int i = 0; i < segmentos; i++)
            puntos[i] = new Vector3(circulo[i].x * radio, altura, circulo[i].y * radio);

        a.Linea.SetPositions(puntos);
        a.Linea.startColor = a.Linea.endColor = color;
        if (!a.Linea.enabled) a.Linea.enabled = true;
    }

    /// Para el cableador de editor y para las pruebas.
    public void Asignar(NoteSpawner spawner, DrumPad[] pads)
    {
        this.spawner = spawner;
        this.pads = pads;
    }
}
