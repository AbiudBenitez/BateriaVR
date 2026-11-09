using UnityEngine;

/// Saca las notas del beatmap antes de su momento y las mueve hacia la pieza que les toca.
///
/// LA ANTICIPACIÓN VA EN SEGUNDOS, NO EN BEATS. En beats, la velocidad visual cambiaría con el
/// tempo y el jugador tendría que recalibrar el ojo en cada pista. En segundos, una nota
/// siempre tarda lo mismo en recorrer su camino, que es lo que permite aprender a anticipar.
public sealed class NoteSpawner : MonoBehaviour
{
    [Header("Fuentes")]
    [SerializeField] MusicalClock reloj;

    [SerializeField, Tooltip("Segundos de cola tras la última nota antes de dar la canción " +
                             "por terminada. Sin ella, los resultados saltan encima del " +
                             "último golpe y no da tiempo ni a oírlo.")]
    float colaSegundos = 2.5f;
    [SerializeField] Beatmap beatmap;

    [SerializeField, Tooltip("Los pads del kit, uno por pieza. La nota viaja hacia el pad cuya " +
                             "Pieza coincide con la suya.")]
    DrumPad[] pads;

    [Header("Aspecto")]
    [SerializeField, Tooltip("Prefab de la nota. Si queda vacío se usa una esfera primitiva, " +
                             "que basta para demostrar el mecanismo.")]
    GameObject prefabNota;

    [SerializeField, Tooltip("Segundos que tarda una nota en llegar desde que aparece. " +
                             "Más tiempo da margen para anticipar; menos exige reflejos.")]
    float anticipacionSegundos = 1.5f;

    [SerializeField, Tooltip("Altura sobre el pad a la que nace la nota.")]
    float alturaDeSalida = 1.2f;

    [SerializeField, Min(0f),
     Tooltip("Altura a la que la nota DEJA de bajar, en metros. No llega hasta el pad a " +
             "propósito: su último cuarto de segundo era su peor momento. Una bola de 8 cm " +
             "posada a un centímetro de un disco de 30 tapa justo el aro que hay que leer, y " +
             "ya no aporta nada que el aro no diga mejor. Lo que la esfera aporta —horizonte " +
             "largo, visible en el aire cuando el pad no se ve— ocurre todo antes de eso.")]
    float alturaMinima = 0.25f;

    [SerializeField, Min(0.01f),
     Tooltip("Segundos finales en los que la nota se encoge hasta desaparecer. Se encoge en " +
             "vez de desvanecerse porque la escala no cuesta nada: desvanecer obligaría a un " +
             "material transparente por nota y a un bloque de propiedades por instancia, o " +
             "sea relleno y memoria por un efecto equivalente.")]
    float desvanecerSegundos = 0.25f;

    [SerializeField, Min(8), Tooltip("Notas que pueden estar visibles a la vez. Se reservan en " +
                                     "Awake: instanciar en el camino del golpe produciría " +
                                     "caídas de frame, y una caída de frame es latencia.")]
    int capacidad = 64;

    [Header("Entrada")]
    [SerializeField, Min(0), Tooltip("Compases de música que suenan ANTES de la primera nota. " +
                                     "Sin ellos las notas caen antes de que el jugador haya " +
                                     "oído el tempo, y los primeros fallos no miden su " +
                                     "precisión sino que la canción lo agarró desprevenido.")]
    int compasesDeEntrada = 2;

    /// Estado de una nota en vuelo.
    struct EnVuelo
    {
        public Transform cuerpo;
        public int indicePendiente;
        public bool activa;
    }

    Beatmap.Nota[] notas;
    NoteMatcher.Pendiente[] pendientes;
    EnVuelo[] vuelo;
    Transform[] destino;          // pad de cada nota, resuelto una vez
    Vector3[] escalaBase;         // tamaño original de cada cuerpo, para poder encogerlo
    int siguienteNota;
    bool arrancado;

    public NoteMatcher.Pendiente[] Pendientes => pendientes;

    /// Si ya no queda nada que tocar.
    ///
    /// Es la última nota MÁS UNA COLA, no un temporizador: cortar por reloj dejaría la música
    /// a medias y el jugador sentiría que algo falló, no que acabó. La cola existe para que
    /// los resultados no salten encima del último golpe, antes de que termine de sonar.
    public bool Terminado
    {
        get
        {
            if (pendientes == null || pendientes.Length == 0) return false;
            if (reloj == null || !reloj.Sonando) return false;

            double ultima = pendientes[pendientes.Length - 1].tiempo;
            return AudioSettings.dspTime > ultima + colaSegundos;
        }
    }
    public float AnticipacionSegundos => anticipacionSegundos;

    /// Dónde está el pad de la nota pendiente `i`, en mundo.
    ///
    /// Lo necesita el marcador para poder mostrar un MISS sobre la pieza que se dejó pasar:
    /// sin esto, una nota no golpeada se contaba pero no se veía en ninguna parte.
    public Vector3 PosicionDe(int i)
    {
        if (destino == null || i < 0 || i >= destino.Length || destino[i] == null)
            return transform.position;
        return destino[i].position;
    }

    void Awake()
    {
        if (reloj == null)
            Debug.LogError($"[NoteSpawner] '{name}' no tiene MusicalClock. Sin reloj no hay " +
                           "momento en el que colocar las notas.", this);
        if (beatmap == null)
            Debug.LogError($"[NoteSpawner] '{name}' no tiene Beatmap. No va a aparecer " +
                           "ninguna nota.", this);
        if (pads == null || pads.Length == 0)
            Debug.LogError($"[NoteSpawner] '{name}' no tiene pads asignados. Las notas no " +
                           "sabrían hacia dónde viajar.", this);

        // Todo el pool se reserva aquí. A partir de este punto no se instancia nada.
        vuelo = new EnVuelo[capacidad];
        escalaBase = new Vector3[capacidad];
        for (int i = 0; i < capacidad; i++)
        {
            GameObject go = prefabNota != null
                ? Instantiate(prefabNota, transform)
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);

            if (prefabNota == null)
            {
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * 0.08f;
                // Un collider en la nota cruzaría el camino del golpe sin aportar nada: la
                // detección es por plano armado, no por colisión.
                Destroy(go.GetComponent<Collider>());
            }
            go.name = $"Nota{i:00}";
            go.SetActive(false);
            vuelo[i].cuerpo = go.transform;
            escalaBase[i] = go.transform.localScale;
        }
    }

    /// Dice qué pista se va a tocar. Se llama ANTES de Comenzar.
    ///
    /// EL CAMPO DEL INSPECTOR SE QUEDA como pista de reserva, y no por pereza: Awake se queja si
    /// no hay beatmap, y ese aviso es el que delata un spawner sin cablear. Si el campo fuera
    /// null por diseño, el aviso tendría que desaparecer y con él la única señal de ese defecto.
    /// Con reserva, la aplicación arranca tocable aunque el catálogo venga vacío.
    ///
    /// Un null aquí NO borra la reserva: quien llama se ha equivocado, y dejar al jugador en una
    /// canción muda es peor que tocar la de siempre.
    public void Usar(Beatmap cual)
    {
        if (cual == null)
        {
            Traza.Anota("[NoteSpawner] me pidieron tocar una pista nula; sigo con la de reserva");
            return;
        }
        beatmap = cual;
    }

    /// Qué pista se va a tocar. Para que la escena se pueda comprobar sin arrancarla.
    public Beatmap Pista => beatmap;

    /// Prepara el beatmap y arranca el reloj. Se llama una vez, al empezar la canción.
    public void Comenzar()
    {
        if (reloj == null || beatmap == null) return;

        // EL RELOJ RECIBE DEL BEATMAP SU PISTA Y SU TEMPO, y antes que nada: todo lo que viene
        // después -los instantes de las notas, los compases de entrada- se calcula con ese
        // tempo. Decírselo después sería calcular la canción de ahora con el tempo de la
        // anterior.
        reloj.Usar(beatmap.pista, beatmap.bpm, beatmap.pulsosPorCompas);

        notas = beatmap.NotasOrdenadas();
        if (notas.Length == 0)
            Debug.LogWarning($"[NoteSpawner] El beatmap '{beatmap.name}' no tiene notas. " +
                             "La canción va a sonar y no va a aparecer nada.", this);

        pendientes = new NoteMatcher.Pendiente[notas.Length];
        destino = new Transform[notas.Length];

        reloj.Comenzar();

        // Las notas se corren hacia adelante por los compases de entrada. La música arranca
        // igual, de modo que el jugador oye el tempo antes de tener que seguirlo — que es
        // exactamente lo que hace un baterista contando los dos primeros compases.
        double entrada = compasesDeEntrada * reloj.PulsosPorCompas;

        for (int i = 0; i < notas.Length; i++)
        {
            pendientes[i].tiempo  = reloj.DspDelBeat(notas[i].beat + entrada);
            pendientes[i].pieza   = notas[i].pieza;
            pendientes[i].juzgada = false;
            destino[i] = PadDe(notas[i].pieza);

            if (destino[i] == null)
            {
                // A la TRAZA, no solo al log: en el visor Debug.Log no llega a logcat, y este
                // defecto se vivió justo así —tres cuartas partes de las notas sin indicador y
                // ni una línea que lo dijera. El síntoma fue "el bombo perdió su guía".
                Traza.Anota($"[NoteSpawner] nota {i} (beat {notas[i].beat}) pide " +
                            $"'{(notas[i].pieza != null ? notas[i].pieza.name : "null")}' y " +
                            "ningun pad la declara: no va a aparecer");
                Debug.LogError($"[NoteSpawner] La nota {i} (beat {notas[i].beat}) pide una " +
                               "pieza que ningún pad declara. Esa nota no va a aparecer.", this);
            }
        }

        siguienteNota = 0;
        arrancado = true;

        if (compasesDeEntrada > 0)
            Debug.Log($"[NoteSpawner] {compasesDeEntrada} compases de entrada: la primera nota " +
                      $"cae en el beat {entrada:F0}, a los " +
                      $"{reloj.Tempo.BeatsASegundos(entrada):F1} s.", this);
    }

    Transform PadDe(DrumKitPiece pieza)
    {
        if (pieza == null || pads == null) return null;
        foreach (var p in pads)
            if (p != null && p.Pieza == pieza) return p.transform;
        return null;
    }

    void Update()
    {
        if (!arrancado || notas == null) return;

        // dspTime se lee UNA vez por frame, como en todo el proyecto.
        double ahora = AudioSettings.dspTime;

        // Sacar las notas que ya entran en la ventana de anticipación.
        while (siguienteNota < notas.Length &&
               pendientes[siguienteNota].tiempo - anticipacionSegundos <= ahora)
        {
            Lanzar(siguienteNota);
            siguienteNota++;
        }

        // Mover las que están en vuelo.
        for (int i = 0; i < vuelo.Length; i++)
        {
            if (!vuelo[i].activa) continue;
            int n = vuelo[i].indicePendiente;
            Transform pad = destino[n];
            if (pad == null) { Apagar(i); continue; }

            double restante = pendientes[n].tiempo - ahora;

            // Pasado su momento y ya resuelta: se retira. Se deja un margen para que una nota
            // juzgada no desaparezca en el mismo frame del golpe, que se vería como un parpadeo.
            if (restante < -0.25 || (pendientes[n].juzgada && restante < 0.0))
            {
                Apagar(i);
                continue;
            }

            float t = Mathf.Clamp01((float)(restante / anticipacionSegundos));

            // Baja de alturaDeSalida a alturaMinima, no a cero: el aro del pad se queda con
            // el último cuarto de segundo, que es donde hace falta ver el pad entero.
            float h = alturaMinima + (alturaDeSalida - alturaMinima) * t;
            vuelo[i].cuerpo.position = pad.position + pad.up * h;

            float enc = Mathf.Clamp01((float)(restante / desvanecerSegundos));
            vuelo[i].cuerpo.localScale = escalaBase[i] * enc;
        }
    }

    void Lanzar(int n)
    {
        if (destino[n] == null) return;

        for (int i = 0; i < vuelo.Length; i++)
        {
            if (vuelo[i].activa) continue;
            vuelo[i].activa = true;
            vuelo[i].indicePendiente = n;
            vuelo[i].cuerpo.gameObject.SetActive(true);
            return;
        }
        // Sin hueco libre no se instancia: perder una nota visible es preferible a una caída
        // de frame en mitad de la canción.
    }

    void Apagar(int i)
    {
        vuelo[i].activa = false;
        vuelo[i].cuerpo.gameObject.SetActive(false);
    }
}
