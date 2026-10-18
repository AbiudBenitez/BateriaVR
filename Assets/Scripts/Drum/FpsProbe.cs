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

        float umbral = 1000f / objetivoFps;
        int bajos = 0;
        for (int i = 0; i < n; i++) if (ms[i] > umbral) bajos++;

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
        };

        string ruta = Path.Combine(Application.persistentDataPath,
            $"fps_{System.DateTime.Now:yyyyMMdd_HHmmss}.json");
        File.WriteAllText(ruta, JsonUtility.ToJson(v, true));
        volcados = n;

        Debug.Log($"[FpsProbe] {n} fotogramas · {v.fpsMedio:F1} fps de media · " +
                  $"p99 {v.msP99:F1} ms · {100f * v.fraccionBajoObjetivo:F1} % por debajo de " +
                  $"{objetivoFps:F0} fps -> {ruta}", this);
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
    }
}
