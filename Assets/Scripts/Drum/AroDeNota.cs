using UnityEngine;

/// Un aro por pad que nace en el borde y se cierra HACIA DENTRO a medida que llega su nota, y
/// que al resolverse vuelve a salir al borde pintado del color del veredicto.
///
/// VA HACIA DENTRO Y NO HACIA FUERA, QUE ES COMO LO HACE OSU, PORQUE EL KIT NO DEJA SITIO. Las
/// dos piezas más juntas son el hi-hat y el tom alto: 0.3253 m entre centros, o sea 2.53 cm
/// entre bordes. Un aro que creciera por fuera pisaría al vecino pasando de 1.17 radios, y dos
/// aros contiguos se cruzarían entre sí. Hacia dentro hay 12.3 cm de recorrido limpio, que a
/// 0.935 m del ojo son 6.4 grados de desplazamiento angular: tres veces más de lo que cabría
/// por fuera.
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
/// VARIOS AROS A LA VEZ POR PAD, COMO SE ACUMULAN LOS CIRCULOS EN OSU. Un solo aro por pad
/// deja invisible la segunda de dos notas seguidas, y los patrones de práctica las tienen: el
/// bombo dobla a 375 ms en 02_Rock_80, a 300 en 03_Rock_100 y a 250 en 04_Rock_120. Con una
/// cuenta de 0.60 s eso son TRES notas de bombo dentro de la ventana al mismo tiempo, y el
/// jugador solo veía la primera — la segunda se adivinaba de memoria, no se leía.
///
/// Aquí la acumulación sale gratis y además dice más que en osu. Como el aro se cierra hacia
/// dentro, la nota más próxima es el aro MÁS PEQUEÑO y la siguiente queda por fuera: dos
/// círculos concéntricos de radio distinto son por sí mismos el orden en que hay que pegar. En
/// osu los círculos se desplazan en diagonal para no taparse, que es una solución al solape y
/// no una señal; aquí el radio ya lleva la información.
///
/// NO SE LLAMA HitRing: ese nombre ya es el historial circular de golpes, que no tiene nada que
/// ver con un aro en el espacio.
public sealed class AroDeNota : MonoBehaviour
{
    /// Los valores afinados, EN UN SOLO SITIO.
    ///
    /// POR QUÉ SON CONSTANTES Y NO SOLO VALORES POR DEFECTO DE LOS CAMPOS. Cambiar el valor por
    /// defecto de un campo en C# NO toca los componentes que ya están serializados en la
    /// escena: Unity guarda el número que tenía el componente cuando se añadió. Este proyecto
    /// ya se cayó por eso con los tamaños de texto, y se volvió a caer aquí: el aro se
    /// rediseñó para cerrarse hacia dentro en 0.60 s, la escena conservó el 2.6 hacia fuera y
    /// una anticipación de 0, y en el visor el aro recorría todo su camino en 50 ms.
    ///
    /// Con las constantes aquí, el inicializador del campo y el cableador de editor leen el
    /// MISMO número, y hay una prueba de escena que comprueba que llegó. Un valor afinado que
    /// vive solo en el inicializador de un campo es un valor que no se puede garantizar.
    public static class Afinado
    {
        /// Radio de partida, en radios del pad. 1.00 es el borde, donde PadVisual ya dibuja un
        /// aro fijo que el jugador conoce.
        public const float RadioInicial = 1.00f;

        /// Radio al que se cierra. Hacia DENTRO: las dos piezas más juntas del kit están a
        /// 0.3253 m entre centros, así que por fuera el techo son 1.17 radios.
        public const float RadioFinal = 0.18f;

        /// El veredicto vuelve a salir al borde.
        public const float RadioVeredicto = 1.00f;

        /// Segundos de cuenta atrás. Regla: min(0.60, 0.8 x IOI). A 79.98 BPM la tarola cae
        /// cada 1.500 s, así que con los 1.5 s de la esfera su aro no se apagaría nunca.
        public const float Anticipacion = 0.60f;

        public const float AlfaInicial = 0.35f;
        public const float AlfaFinal = 1.00f;

        /// Más que los 0.18 s del destello blanco de DestelloPad, y un tercio del pulso.
        public const float DuracionVeredicto = 0.25f;

        /// El Miss dura más y se sostiene: por omisión no trae destello que lleve la mirada.
        public const float DuracionMiss = 0.45f;

        /// Opacidades graduadas para no depender del tono: verde, ámbar y rojo es la peor
        /// terna posible para la deuteranopía y la protanopía.
        public const float PicoPerfect = 1.00f;
        public const float PicoGood = 0.55f;
        public const float PicoMiss = 0.40f;

        /// Fino porque el aro se cierra hasta 2.7 cm de radio: 1.2 cm a ese tamaño es un disco.
        public const float Grosor = 0.005f;

        /// Aros de cuenta atrás simultáneos por pad.
        ///
        /// La cuenta más corta entre dos notas de la misma pieza en todo el material es de 250
        /// ms, el bombo de 04_Rock_120. Con una ventana de 0.60 s caben tres, así que CUATRO
        /// deja un margen. Si algún día entra un patrón de semicorcheas a 120 —125 ms— harían
        /// falta cinco, y el componente lo avisa por la Traza en vez de tragarse notas.
        public const int Capas = 4;
    }

    [SerializeField, Tooltip("De aquí salen las notas pendientes y su instante.")]
    NoteSpawner spawner;

    [SerializeField, Tooltip("Los pads que llevan aro, uno por pieza.")]
    DrumPad[] pads;

    [Header("Cuenta atrás")]
    [SerializeField, Tooltip("Radio del que parte el aro, en radios del pad. 1.00 es el borde " +
                             "mismo, donde PadVisual ya dibuja un aro fijo: la cuenta nace " +
                             "encima de un punto de referencia que el jugador ya conoce.")]
    float radioInicial = Afinado.RadioInicial;

    [SerializeField, Tooltip("Radio al que se cierra, en radios del pad.")]
    float radioFinal = Afinado.RadioFinal;

    [SerializeField, Tooltip("Radio al que se dibuja el veredicto, en radios del pad. En el " +
                             "borde: el aro se cierra hacia dentro y el veredicto vuelve a " +
                             "salir al borde, de modo que son un solo gesto con dos extremos " +
                             "nítidos.")]
    float radioVeredicto = Afinado.RadioVeredicto;

    [SerializeField, Min(0.05f),
     Tooltip("Segundos de cuenta atrás. NO la anticipación del spawner. A 79.98 BPM la tarola " +
             "cae en los pulsos 2 y 4, o sea cada 1.500 s: con los 1.5 s de la esfera su aro " +
             "no se apagaría nunca y dejaría de significar algo. Regla: min(0.60, 0.8 x IOI).")]
    float anticipacionSegundos = Afinado.Anticipacion;

    [SerializeField, Tooltip("Color del aro mientras cuenta. Frío a propósito: los tres " +
                             "veredictos son cálidos, así que esperar y haber resuelto no se " +
                             "confunden ni de reojo.")]
    Color colorEspera = new Color(0.62f, 0.80f, 0.95f);

    [SerializeField, Range(0f, 1f), Tooltip("Opacidad del aro al empezar la cuenta.")]
    float alfaInicial = Afinado.AlfaInicial;

    [SerializeField, Range(0f, 1f), Tooltip("Opacidad al llegar el momento del golpe.")]
    float alfaFinal = Afinado.AlfaFinal;

    [Header("Veredicto")]
    [SerializeField] Color colorPerfect = new Color(0.40f, 0.85f, 0.55f);
    [SerializeField] Color colorGood    = new Color(0.96f, 0.70f, 0.51f);
    [SerializeField] Color colorMiss    = new Color(0.90f, 0.45f, 0.45f);

    [SerializeField, Tooltip("Segundos del borde pintado en Perfect y Good. 0.25 no es " +
                             "redondeo: es más que los 0.18 del destello blanco de DestelloPad, " +
                             "así que el color sobrevive al lavado del blanco, y es un tercio " +
                             "del pulso, así que se ha ido antes de que entre el aro siguiente.")]
    float duracionVeredicto = Afinado.DuracionVeredicto;

    [SerializeField, Tooltip("Segundos del borde en Miss. Más largo y sostenido: un Miss por " +
                             "omisión no trae destello de piel que lleve la mirada al pad, y " +
                             "puede que el jugador no estuviera mirando ahí.")]
    float duracionMiss = Afinado.DuracionMiss;

    [SerializeField, Range(0f, 1f),
     Tooltip("Opacidad de cada veredicto: Perfect, Good, Miss. SON DISTINTAS A PROPOSITO. " +
             "Verde, ámbar y rojo es la peor terna posible para la deuteranopía y la " +
             "protanopía, que afectan a cerca del 8 % de los hombres. Con el brillo graduado " +
             "el veredicto se distingue sin depender del tono.")]
    float picoPerfect = Afinado.PicoPerfect;

    [SerializeField, Range(0f, 1f)] float picoGood = Afinado.PicoGood;
    [SerializeField, Range(0f, 1f)] float picoMiss = Afinado.PicoMiss;

    [Header("Trazo")]
    [SerializeField, Min(12), Tooltip("Segmentos del círculo. 48 ya no se ve poligonal a 50 cm.")]
    int segmentos = 48;

    [SerializeField, Min(1),
     Tooltip("Cuentas atrás simultáneas por pad. El bombo de 04_Rock_120 dobla a 250 ms, así " +
             "que en la ventana de 0.60 s caben tres notas suyas a la vez. Con una sola capa " +
             "la segunda no se ve y hay que adivinarla de memoria.")]
    int capasPorPad = Afinado.Capas;

    [SerializeField, Tooltip("Grosor del trazo, en metros. Fino porque el aro se cierra hasta " +
                             "2.7 cm de radio: un trazo de 1.2 cm a ese tamaño ya no es un aro, " +
                             "es un disco.")]
    float grosor = Afinado.Grosor;

    [SerializeField, Tooltip("A cuánto flota sobre el plano del pad, en metros. Sin esto el " +
                             "aro y la piel del pad quedan en el mismo plano y compiten por " +
                             "el z-buffer: el trazo aparece y desaparece a trozos según el " +
                             "ángulo de la cabeza.")]
    float altura = 0.012f;

    sealed class Aro
    {
        public DrumPad Pad;
        public LineRenderer[] Capas;        // una cuenta atrás por nota próxima
        public LineRenderer Veredicto;      // trazo propio: no compite con las cuentas
        public int Cursor;                  // por dónde va este pad en las notas pendientes
        public float RestanteVeredicto;
        public float DuracionVeredicto;
        public float PicoVeredicto;
        public bool SostenidoVeredicto;
        public Color ColorVeredicto;
    }

    Aro[] aros;
    Vector2[] circulo;                      // círculo unitario, calculado una vez
    Vector3[] puntos;                       // buffer de escritura, se reutiliza cada frame
    double[] proximas;                      // instantes de las notas próximas de un pad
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

        // UNA ANTICIPACION DE CERO NO SE SUJETA EN SILENCIO. La versión anterior la subía a
        // 0.05 s con un Mathf.Max, y el resultado fue un aro que recorría sus 12 cm en
        // cincuenta milisegundos: imposible de leer y sin una sola pista de por qué. Pasar de
        // callar a avisar es la diferencia entre un defecto de media hora y uno de una sesión
        // entera con el visor puesto.
        if (anticipacionSegundos <= 0f)
        {
            Traza.Anota($"[AroDeNota] anticipacionSegundos serializado en " +
                        $"{anticipacionSegundos}: el valor de la escena es viejo. Se usa " +
                        $"{Afinado.Anticipacion} s. Pasa 'Cablear juego de ritmo'.");
            anticipacionSegundos = Afinado.Anticipacion;
        }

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
        proximas = new double[Mathf.Max(1, capasPorPad)];

        // Un material compartido por todos los aros. El color va en el LineRenderer, que es
        // propiedad del componente y no del material, así que siete aros de siete colores
        // distintos no obligan a siete materiales.
        var shader = Shader.Find("Sprites/Default");
        // A LA TRAZA, NO AL LOG. Shader.Find solo encuentra lo que el APK incluye, y un shader
        // que falta funciona en el editor y devuelve null en el visor. Sin aviso por el unico
        // canal que llega al Quest, el sintoma seria "los aros no salen" sin una sola pista.
        if (shader == null)
            Traza.Anota("[AroDeNota] Sprites/Default no esta en el APK: los aros no se ven");
        var material = shader != null ? new Material(shader) : null;

        aros = new Aro[pads.Length];
        for (int i = 0; i < pads.Length; i++)
        {
            int cuantas = Mathf.Max(1, capasPorPad);
            var capas = new LineRenderer[cuantas];
            for (int c = 0; c < cuantas; c++)
                capas[c] = Trazo(pads[i].transform, $"AroDeNota{c}", material);

            aros[i] = new Aro
            {
                Pad = pads[i],
                Capas = capas,
                // El veredicto lleva trazo PROPIO. Si reutilizara la capa 0, el color se
                // comería la cuenta atrás de la nota siguiente justo en los patrones donde
                // las notas van seguidas, que es cuando más falta hace verla.
                Veredicto = Trazo(pads[i].transform, "AroVeredicto", material),
            };
        }
    }

    /// Un trazo circular colgado del pad, apagado.
    LineRenderer Trazo(Transform padre, string nombre, Material material)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;

        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;       // sigue al pad si el calibrador mueve el kit
        lr.loop = true;
        lr.positionCount = segmentos;
        // El grosor NO cambia mientras el aro se cierra: un aro que adelgaza al acercarse se
        // leería como que se está apagando, justo cuando más dice.
        lr.widthMultiplier = grosor;
        lr.numCapVertices = 0;
        lr.numCornerVertices = 0;
        // Alineado a la vista, como el círculo de LimiteSeguro: un trazo de medio centímetro
        // tumbado en el plano del pad se ve de canto en cuanto bajas la cabeza, y de canto no
        // se ve. Mirando a la cámara se lee desde cualquier ángulo.
        lr.alignment = LineAlignment.View;
        if (material != null) lr.material = material;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.enabled = false;
        return lr;
    }

    /// Pinta el borde del pad con el color del veredicto. Lo llama el marcador, que es quien
    /// juzga: dos componentes decidiendo por separado qué es un Miss acabarían discrepando.
    public void Veredicto(DrumKitPiece pieza, HitJudge.Veredicto v)
    {
        if (aros == null || pieza == null) return;
        for (int i = 0; i < aros.Length; i++)
        {
            if (aros[i].Pad == null || aros[i].Pad.Pieza != pieza) continue;
            bool esMiss = v == HitJudge.Veredicto.Miss;
            aros[i].DuracionVeredicto = esMiss ? duracionMiss : duracionVeredicto;
            aros[i].RestanteVeredicto = aros[i].DuracionVeredicto;
            aros[i].SostenidoVeredicto = esMiss;
            aros[i].PicoVeredicto = v == HitJudge.Veredicto.Perfect ? picoPerfect
                                  : v == HitJudge.Veredicto.Good    ? picoGood
                                                                    : picoMiss;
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

        float cuenta = anticipacionSegundos;

        // dspTime se lee UNA vez por frame, como en todo el proyecto.
        double ahora = AudioSettings.dspTime;
        float dt = Time.deltaTime;

        for (int i = 0; i < aros.Length; i++)
        {
            var a = aros[i];
            if (a.Pad == null) continue;

            // El veredicto va en su PROPIO trazo y no apaga las cuentas atrás. Antes las
            // tapaba: en un patrón de bombos seguidos, acertar una nota borraba de la vista la
            // siguiente durante un cuarto de segundo, que es justo cuando hay que verla.
            if (a.RestanteVeredicto > 0f)
            {
                a.RestanteVeredicto -= dt;
                float k = Mathf.Clamp01(a.RestanteVeredicto / Mathf.Max(0.01f, a.DuracionVeredicto));
                var c = a.ColorVeredicto;
                // Sostenido en el Miss y con caída al final; en los otros dos se va solo.
                c.a = a.PicoVeredicto * (a.SostenidoVeredicto ? Mathf.Clamp01(k / 0.25f) : k * k);
                Dibujar(a.Veredicto, a.Pad.Radius * radioVeredicto, c);
            }
            else if (a.Veredicto.enabled) a.Veredicto.enabled = false;

            // TODAS las notas próximas de este pad, no solo la primera. Como el aro se cierra
            // hacia dentro, la más inminente es el aro más pequeño y las siguientes quedan por
            // fuera: el radio es por sí mismo el orden en que hay que pegar.
            int cuantas = Proximas(a.Pad.Pieza, ref a.Cursor, pend, ahora, cuenta, proximas);

            for (int c = 0; c < a.Capas.Length; c++)
            {
                if (c >= cuantas)
                {
                    if (a.Capas[c].enabled) a.Capas[c].enabled = false;
                    continue;
                }

                // t va de 1 cuando aparece a 0 en el momento del golpe. Lineal, como el
                // círculo de aproximación de osu: un aro con aceleración obliga a aprender la
                // curva antes de poder leer el instante, y aquí se mide el ritmo, no la curva.
                float t = Mathf.Clamp01((float)((proximas[c] - ahora) / cuenta));
                float radios = Mathf.Lerp(radioFinal, radioInicial, t);   // t = 1 en el borde
                var color = colorEspera;
                color.a = Mathf.Lerp(alfaFinal, alfaInicial, t);
                Dibujar(a.Capas[c], a.Pad.Radius * radios, color);
            }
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

    /// Sólo la próxima, o -1 si no hay ninguna en la ventana.
    ///
    /// PARA PRUEBAS Y LECTURA, NO PARA EL CAMINO CALIENTE: reserva su propio arreglo. Update
    /// usa Proximas con el buffer que ya tiene reservado desde Awake.
    public static double ProximaNota(DrumKitPiece pieza, ref int cursor,
                                     NoteMatcher.Pendiente[] pend, double ahora, float cuenta)
    {
        var una = new double[1];
        return Proximas(pieza, ref cursor, pend, ahora, cuenta, una) > 0 ? una[0] : -1.0;
    }

    /// Escribe en `destino` los instantes de las próximas notas de `pieza` que caen dentro de
    /// la cuenta atrás, en orden, y devuelve cuántas. Como mucho `destino.Length`.
    ///
    /// EL BUFFER LO PONE QUIEN LLAMA. Devolver una lista asignaría memoria en cada frame, y en
    /// este proyecto eso está prohibido por una razón medida: el recolector de basura produce
    /// caídas de fotograma, y una caída de fotograma es latencia.
    ///
    /// Si hay MÁS notas de las que caben, el resto se descarta y queda constancia: es
    /// preferible a tragárselas en silencio, porque el síntoma sería «la tercera nota no se
    /// ve» y es exactamente el defecto que estas capas vienen a arreglar.
    public static int Proximas(DrumKitPiece pieza, ref int cursor,
                               NoteMatcher.Pendiente[] pend, double ahora, float cuenta,
                               double[] destino)
    {
        if (pend == null || pieza == null || destino == null || destino.Length == 0) return 0;

        // El cursor sólo avanza. Las notas vienen ordenadas por tiempo, de modo que una vez
        // pasada una nota -o descartada por ser de otra pieza- no hay que volver a mirarla.
        while (cursor < pend.Length)
        {
            ref var p = ref pend[cursor];
            if (p.pieza != pieza) { cursor++; continue; }
            // El cursor NO pasa de largo en el instante exacto. Si lo hiciera, el aro se
            // apagaria al llegar el momento y volveria a encenderse con el color del
            // veredicto hasta 60 ms despues: cuatro fotogramas en blanco justo en el golpe.
            // Se mantiene cerrado hasta que el marcador resuelva la nota o expire la ventana.
            if (p.juzgada || p.tiempo < ahora - ToleranciaSegundos) { cursor++; continue; }
            break;
        }

        int cuantas = 0;
        for (int i = cursor; i < pend.Length; i++)
        {
            if (pend[i].pieza != pieza) continue;
            if (pend[i].juzgada) continue;
            if (pend[i].tiempo < ahora - ToleranciaSegundos) continue;
            // Ordenadas por tiempo: la primera que se sale de la ventana cierra la búsqueda.
            if (pend[i].tiempo - ahora > cuenta) break;

            if (cuantas == destino.Length)
            {
                Traza.Anota($"[AroDeNota] mas de {destino.Length} notas de " +
                            $"'{pieza.name}' en la ventana de {cuenta:F2} s: la siguiente no " +
                            "se dibuja. Sube capasPorPad.");
                break;
            }
            destino[cuantas++] = pend[i].tiempo;
        }
        return cuantas;
    }

    void Dibujar(LineRenderer linea, float radio, Color color)
    {
        for (int i = 0; i < segmentos; i++)
            puntos[i] = new Vector3(circulo[i].x * radio, altura, circulo[i].y * radio);

        linea.SetPositions(puntos);
        linea.startColor = linea.endColor = color;
        if (!linea.enabled) linea.enabled = true;
    }

    /// Para el cableador de editor y para las pruebas.
    public void Asignar(NoteSpawner spawner, DrumPad[] pads)
    {
        this.spawner = spawner;
        this.pads = pads;
    }
}
