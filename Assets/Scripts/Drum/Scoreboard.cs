using System;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;

/// Juzga cada golpe contra la nota que le toca y lleva la cuenta.
///
/// Hereda de DrumHitSink y se registra en el DrumHitFanout, igual que DrumVoice, HapticSink y
/// HitReadout: el golpe llega a todos los interesados sin que ninguno conozca a los demás.
///
/// El golpe solo actualiza contadores; el texto se arma en Update a ritmo limitado. Formatear
/// cadenas por golpe asignaría memoria en el camino caliente.
public sealed class Scoreboard : DrumHitSink
{
    [SerializeField] NoteSpawner spawner;
    [SerializeField] MusicalClock reloj;
    [SerializeField] TMP_Text texto;

    [SerializeField, Tooltip("Muestra el veredicto sobre el pad golpeado. Sin esto, leer el " +
                             "resultado obliga a dejar de ver los pads, que en VR es dejar " +
                             "de ver lo que estás tocando.")]
    JudgePopup globos;

    [SerializeField, Tooltip("Pinta el borde del pad con el color del veredicto. Va además " +
                             "del texto, no en su lugar: el texto dice QUÉ y el borde dice " +
                             "DÓNDE sin tapar nada, que es lo que el globo del bombo no puede " +
                             "porque cae justo sobre el pad de encima.")]
    AroDeNota aros;

    [Header("Ventanas, en milisegundos")]
    [SerializeField, Tooltip("Dentro de esto cuenta como Perfect. El valor por defecto es el " +
                             "criterio Go/No-Go del acta, y es seis veces el error medido del " +
                             "sistema: lo que se mide es al jugador, no al motor.")]
    double ventanaPerfectMs = HitJudge.VentanaPerfectMs;

    [SerializeField, Tooltip("Dentro de esto cuenta como Good; más allá, Miss.")]
    double ventanaGoodMs = HitJudge.VentanaGoodMs;

    [SerializeField, Tooltip("Refrescos por segundo del texto. El ojo no lee más rápido y " +
                             "armar la cadena cuesta.")]
    float refrescosPorSegundo = 10f;

    [Header("Métricas de sesión")]
    [SerializeField, Min(16), Tooltip("Golpes que caben sin que los arreglos tengan que " +
                                      "crecer. Una realocación en mitad de la canción produce " +
                                      "una caída de frame, y una caída de frame es latencia.")]
    int capacidadGolpes = 1024;

    [SerializeField, Tooltip("Si se desmarca, no se escribe el archivo de métricas. Útil para " +
                             "sesiones de prueba que no deben ensuciar los datos.")]
    bool exportarMetricas = true;

    // Se reservan en Awake y no vuelven a crecer.
    double[] desfases;
    double[] instantes;
    double[] esperados;     // instante en que TOCABA cada nota acertada
    int golpes;

    int perfect, good, miss;
    double ultimoDesfaseMs;
    bool huboGolpe;

    StringBuilder sb;
    float siguienteRefresco;
    bool sucio;

    public int Perfect => perfect;
    public int Good    => good;
    public int Miss    => miss;

    /// Desviación típica de los desfases, en milisegundos. NaN si no hay golpes suficientes.
    public double PrecisionMs => SessionStats.Calcular(desfases, golpes).desviacionMs;

    /// Desviación típica de los intervalos propios, en milisegundos.
    public double ConstanciaMs => SessionStats.ConstanciaPulsoMs(instantes, esperados, golpes);

    /// Vuelve a cero para una partida nueva.
    ///
    /// Sin esto, repetir desde los resultados acumularía la sesión anterior: la segunda
    /// partida arrastraría los aciertos de la primera y el jugador vería un marcador que no
    /// corresponde a lo que acaba de tocar.
    ///
    /// golpesVolcados también se reinicia. Es el guardián que impide volcar dos veces la misma
    /// sesión; dejarlo con el valor anterior haría que la segunda partida no se volcara hasta
    /// superar en golpes a la primera.
    public void Reiniciar()
    {
        golpes = 0;
        golpesVolcados = 0;
        perfect = 0;
        good = 0;
        miss = 0;
    }

    /// Notas acertadas sobre notas resueltas. Es la precisión que pide el entregable.
    public float Precision
    {
        get
        {
            int total = perfect + good + miss;
            return total == 0 ? 0f : 100f * (perfect + good) / total;
        }
    }

    void Awake()
    {
        sb = new StringBuilder(160);

        // Toda la memoria de las métricas se reserva aquí. A partir de este punto, Handle no
        // asigna: escribir en un arreglo ya reservado no pasa por el recolector de basura.
        desfases  = new double[capacidadGolpes];
        instantes = new double[capacidadGolpes];
        esperados = new double[capacidadGolpes];
        if (spawner == null)
            Debug.LogError($"[Scoreboard] '{name}' no tiene NoteSpawner. No habría notas " +
                           "contra las que juzgar y todos los golpes se ignorarían.", this);
        if (reloj == null)
            Debug.LogError($"[Scoreboard] '{name}' no tiene MusicalClock.", this);
        if (texto == null)
            Debug.LogError($"[Scoreboard] '{name}' no tiene TMP_Text. Se juzgaría bien y no " +
                           "se vería nada.", this);
    }

    public override void Handle(in DrumHit hit)
    {
        if (spawner == null || hit.Pad == null) return;

        // Un golpe que no viene de una mano es una demostracion del tutorial, no del
        // jugador. REGLA GENERAL: todo destino que MIDA al jugador filtra por mano; los que
        // solo dan realimentacion -voz, visual, lectura en pantalla- no, porque la
        // demostracion tiene que sonar y verse igual que un golpe real.
        if (!HapticSink.VieneDeUnaMano(hit.Hand)) return;


        var pend = spawner.Pendientes;
        if (pend == null) return;

        // La ventana de búsqueda es la de Miss: fuera de ella el golpe no se refiere a
        // ninguna nota, y se ignora sin penalizar.
        double ventanaSeg = Mathf.Max((float)ventanaPerfectMs, (float)ventanaGoodMs) / 1000.0;
        int i = NoteMatcher.Elegir(pend, hit.ImpactDsp, hit.Pad.Pieza, ventanaSeg);
        if (i < 0) return;

        double desfaseMs = (hit.ImpactDsp - pend[i].tiempo) * 1000.0;
        var v = HitJudge.Juzgar(desfaseMs, ventanaPerfectMs, ventanaGoodMs);

        pend[i].juzgada = true;
        switch (v)
        {
            case HitJudge.Veredicto.Perfect: perfect++; break;
            case HitJudge.Veredicto.Good:    good++;    break;
            default:                         miss++;    break;
        }

        // El veredicto aparece donde el jugador ya está mirando: sobre el pad golpeado.
        if (globos != null) globos.Mostrar(v, hit.Pad.Center);
        if (aros != null) aros.Veredicto(hit.Pad.Pieza, v);

        // Si se desborda la capacidad se deja de registrar en lugar de realocar: perder una
        // muestra de diagnóstico es preferible a falsear la medición con un tirón del
        // recolector de basura justo en el camino del golpe.
        if (golpes < desfases.Length)
        {
            desfases[golpes]  = desfaseMs;
            instantes[golpes] = hit.ImpactDsp;
            // El instante de la nota, para que un hueco por nota fallada no se cuente como
            // irregularidad del pulso: se esperaba ese hueco.
            esperados[golpes] = pend[i].tiempo;
            golpes++;
        }

        ultimoDesfaseMs = desfaseMs;
        huboGolpe = true;
        sucio = true;
    }

    void Update()
    {
        // Notas cuyo momento pasó sin que nadie las golpeara: Miss por omisión.
        var pend = spawner != null ? spawner.Pendientes : null;
        if (pend != null)
        {
            double ahora = AudioSettings.dspTime;
            double limite = Mathf.Max((float)ventanaPerfectMs, (float)ventanaGoodMs) / 1000.0;
            for (int i = 0; i < pend.Length; i++)
            {
                if (pend[i].juzgada) continue;
                if (ahora - pend[i].tiempo <= limite) continue;
                pend[i].juzgada = true;
                miss++;
                sucio = true;

                // El MISS tiene que VERSE, y es el único veredicto que no nace de un golpe.
                //
                // Antes era inalcanzable por las dos vías: una nota no golpeada se contaba aquí
                // sin avisar a nadie, y un golpe emparejado tampoco podía darlo, porque
                // NoteMatcher busca dentro de la ventana de Miss y HitJudge solo devuelve Miss
                // FUERA de ella. El jugador fallaba y no veía nada.
                if (globos != null) globos.Mostrar(HitJudge.Veredicto.Miss, spawner.PosicionDe(i));
                if (aros != null) aros.Veredicto(pend[i].pieza, HitJudge.Veredicto.Miss);
            }
        }

        if (!sucio || texto == null || Time.unscaledTime < siguienteRefresco) return;
        siguienteRefresco = Time.unscaledTime + 1f / Mathf.Max(1f, refrescosPorSegundo);
        sucio = false;

        sb.Clear();
        sb.Append("Perfect ").Append(perfect)
          .Append("   Good ").Append(good)
          .Append("   Miss ").Append(miss).Append('\n');
        sb.Append("Precisión ").Append(Precision.ToString("F0")).Append(" %");
        if (huboGolpe)
            sb.Append("\nÚltimo ").Append(ultimoDesfaseMs.ToString("+0;-0")).Append(" ms");
        texto.SetText(sb);
    }

    // ---------------------------------------------------------------- métricas de sesión

    [Serializable]
    class Conteo
    {
        public int total;
        public int perfect;
        public int good;
        public int miss;
    }

    [Serializable]
    class Volcado
    {
        public string sesion;
        public double bpm;
        public Conteo notas = new();
        public int aciertos;
        public float precisionPorcentaje;
        public SessionStats.Resumen precisionTemporal;
        public double constanciaPulsoMs;
        public double[] desfases;
    }

    /// Cuántos golpes se han escrito ya a disco.
    ///
    /// OnApplicationPause(true) y OnApplicationQuit se disparan los DOS al cerrar la
    /// aplicación, con un segundo de diferencia, y cada uno producía un archivo. Quedaban
    /// pares de volcados idénticos con nombres distintos y al revisarlos había que adivinar
    /// cuál era cuál. Es la misma guarda que lleva LatencyProbe.
    int golpesVolcados;

    void OnApplicationPause(bool pausada) { if (pausada) Volcar(); }
    void OnApplicationQuit() => Volcar();

    void Volcar()
    {
        if (!exportarMetricas) return;
        if (golpes <= golpesVolcados && golpes > 0) return;

        var v = new Volcado
        {
            sesion = System.DateTime.Now.ToString("s"),
            bpm = reloj != null && reloj.Tempo != null ? reloj.Tempo.BpmEn(0.0) : 0.0,
            aciertos = perfect + good,
            precisionPorcentaje = Precision,
            precisionTemporal = SessionStats.Calcular(desfases, golpes),
            constanciaPulsoMs = SessionStats.ConstanciaPulsoMs(instantes, esperados, golpes),
        };
        v.notas.total   = perfect + good + miss;
        v.notas.perfect = perfect;
        v.notas.good    = good;
        v.notas.miss    = miss;

        // Los desfases crudos van además del resumen. Un informe que solo lleva promedios no
        // se puede reanalizar: con los datos en bruto se pueden hacer gráficas o recalcular
        // si cambia el criterio.
        v.desfases = new double[golpes];
        System.Array.Copy(desfases, v.desfases, golpes);

        string ruta = Path.Combine(Application.persistentDataPath,
            $"sesion_{System.DateTime.Now:yyyyMMdd_HHmmss}.json");
        File.WriteAllText(ruta, JsonUtility.ToJson(v, true));
        golpesVolcados = golpes;

        Debug.Log($"[Scoreboard] Sesión volcada: {golpes} golpes, " +
                  $"precisión {Precision:F0} %, " +
                  $"constancia {v.constanciaPulsoMs:F1} ms -> {ruta}", this);
    }
}
