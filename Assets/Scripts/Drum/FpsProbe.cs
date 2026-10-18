using System.IO;
using UnityEngine;

/// Mide los fotogramas por segundo y los vuelca al cerrar.
///
/// Es la medida de éxito 5: sostener 72 fps durante una sesión completa. Hasta ahora estaba en
/// cero porque nunca se midió, no porque fallara.
///
/// Se registra el TIEMPO DE CADA FOTOGRAMA, no un promedio. Un promedio de 72 esconde las
/// caídas, y lo que arruina la experiencia en realidad virtual son justo las caídas: treinta
/// fotogramas malos entre mil buenos se notan, y el promedio no los ve.
public sealed class FpsProbe : MonoBehaviour
{
    [SerializeField, Min(600), Tooltip("Fotogramas que caben sin que la lista crezca. A 72 fps, " +
                                       "40000 son unos nueve minutos.")]
    int capacidad = 40000;

    [SerializeField, Tooltip("Objetivo del visor. Marca el umbral contra el que se cuenta.")]
    float objetivoFps = 72f;

    float[] tiempos;
    int n;

    void Awake()
    {
        tiempos = new float[capacidad];
        Application.targetFrameRate = -1;      // que el motor no limite la medición
    }

    void Update()
    {
        // Se descarta el primer segundo: la carga de escena produce fotogramas largos que no
        // representan el funcionamiento normal.
        if (Time.unscaledTime < 1f) return;
        if (n < tiempos.Length) tiempos[n++] = Time.unscaledDeltaTime;
    }

    void OnApplicationPause(bool pausada) { if (pausada) Volcar(); }
    void OnApplicationQuit() => Volcar();

    int volcados;

    void Volcar()
    {
        if (n <= volcados || n == 0) return;

        var ms = new float[n];
        for (int i = 0; i < n; i++) ms[i] = tiempos[i] * 1000f;
        System.Array.Sort(ms);

        float media = 0f;
        for (int i = 0; i < n; i++) media += ms[i];
        media /= n;

        // UN FOTOGRAMA QUE LLEGA EN VSYNC NO ES UNA CAÍDA.
        //
        // El primer criterio contaba todo lo que pasara de 1000/72 = 13.889 ms, y como el
        // visor entrega exactamente a ese intervalo, el redondeo de coma flotante mandaba la
        // mitad de los fotogramas a cada lado: reportó 60.6 % de caídas sobre una corrida que
        // iba clavada a 72 fps. El defecto era del criterio, no del render.
        //
        // Una caída de verdad es haber PERDIDO un vsync: el fotograma tardó más de un
        // intervalo y medio, así que el visor tuvo que repetir imagen. Eso sí se siente.
        float vsync = 1000f / objetivoFps;
        float umbral = vsync * 1.5f;
        int bajos = 0;
        for (int i = 0; i < n; i++) if (ms[i] > umbral) bajos++;

        // Histograma en múltiplos de vsync. Un informe que solo lleva percentiles no se puede
        // reanalizar, y es justo lo que acaba de hacer falta para desmontar el falso 60 %.
        var hist = new int[6];
        for (int i = 0; i < n; i++)
        {
            int b = Mathf.Clamp(Mathf.FloorToInt(ms[i] / vsync), 0, hist.Length - 1);
            hist[b]++;
        }

        var v = new Volcado
        {
            fotogramas = n,
            fpsMedio = 1000f / media,
            msMediana = ms[n / 2],
            msP95 = ms[Mathf.Min(n - 1, (int)(n * 0.95f))],
            msP99 = ms[Mathf.Min(n - 1, (int)(n * 0.99f))],
            msPeor = ms[n - 1],
            objetivoFps = objetivoFps,
            fotogramasBajoObjetivo = bajos,
            fraccionBajoObjetivo = (float)bajos / n,
            umbralDeCaidaMs = umbral,
            enVsync = hist[0] + hist[1],
            dosVsync = hist[2],
            tresOMasVsync = hist[3] + hist[4] + hist[5],
        };

        string ruta = Path.Combine(Application.persistentDataPath,
            $"fps_{System.DateTime.Now:yyyyMMdd_HHmmss}.json");
        File.WriteAllText(ruta, JsonUtility.ToJson(v, true));
        volcados = n;

        Debug.Log($"[FpsProbe] {n} fotogramas · {v.fpsMedio:F1} fps de media · " +
                  $"p99 {v.msP99:F1} ms · {v.enVsync} en vsync, {v.dosVsync} perdieron uno, " +
                  $"{v.tresOMasVsync} tirones -> {ruta}", this);
    }

    [System.Serializable]
    class Volcado
    {
        public int fotogramas;
        public float fpsMedio;
        public float msMediana;
        public float msP95;
        public float msP99;
        public float msPeor;
        public float objetivoFps;
        public int fotogramasBajoObjetivo;
        public float fraccionBajoObjetivo;
        public float umbralDeCaidaMs;
        public int enVsync;          // llegaron a tiempo
        public int dosVsync;         // perdieron uno: el visor repitio imagen
        public int tresOMasVsync;    // tirones visibles
    }
}
