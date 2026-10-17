using UnityEngine;

/// Posición dentro de la canción, derivada del reloj de audio.
///
/// Nunca del tiempo de frame: el frame es irregular y acumula deriva, y a lo largo de una
/// canción de tres minutos la desincronización se vuelve audible. Es el mismo motivo por el
/// que la detección de golpe usa dspTime.
public sealed class MusicalClock : MonoBehaviour
{
    [Header("Música")]
    [SerializeField] AudioSource musica;

    [SerializeField, Tooltip("Tempo de la pista, en pulsos por minuto. Lo determina el área " +
                             "de música; un valor aproximado desincroniza a los pocos compases.")]
    double bpm = 120.0;

    [SerializeField, Min(1), Tooltip("Pulsos por compás: 4 para 4/4, 3 para 3/4.")]
    int pulsosPorCompas = 4;

    [Header("Arranque")]
    [SerializeField, Tooltip("Margen antes de que suene la música, en segundos. Da tiempo al " +
                             "sistema de audio a prepararse y abre espacio para la cuenta " +
                             "regresiva: los beats negativos son válidos.")]
    double margenArranque = 0.1;

    ITempoMap tempo;
    double dspDeArranque;
    bool sonando;
    bool yaAvise;

    public bool Sonando => sonando;
    public int PulsosPorCompas => pulsosPorCompas;
    public ITempoMap Tempo => tempo;

    void Awake()
    {
        tempo = new TempoConstante(bpm);
        if (musica == null)
            Debug.LogError($"[MusicalClock] '{name}' no tiene AudioSource. La canción no va " +
                           "a sonar y el reloj no tendrá nada que medir.", this);
    }

    /// Agenda la música y pone el reloj en marcha.
    ///
    /// Se agenda con PlayScheduled en lugar de llamar a Play() y anotar dspTime después:
    /// entre esas dos líneas transcurre un tiempo desconocido que queda como desfase constante
    /// durante toda la pieza. No se nota al principio y es evidente al minuto dos.
    public void Comenzar()
    {
        if (musica == null || musica.clip == null)
        {
            Debug.LogError($"[MusicalClock] '{name}' no tiene clip que reproducir.", this);
            return;
        }

        dspDeArranque = AudioSettings.dspTime + margenArranque;
        musica.PlayScheduled(dspDeArranque);
        sonando = true;

        Debug.Log($"[MusicalClock] Canción agendada para dsp={dspDeArranque:F3}, " +
                  $"{bpm} BPM, compás de {pulsosPorCompas}. " +
                  $"Cuenta regresiva: {margenArranque:F2} s.", this);
    }

    public void Detener()
    {
        if (musica != null) musica.Stop();
        sonando = false;
    }

    /// Beat correspondiente a un instante del reloj DSP.
    ///
    /// Es el método que usa el juego de ritmo para puntuar: DrumHit.ImpactDsp ya viene en este
    /// mismo reloj, de modo que puntuar un golpe no necesita compensación de latencia alguna.
    public double BeatEn(double dsp)
    {
        if (!sonando)
        {
            if (!yaAvise)
            {
                Debug.LogWarning($"[MusicalClock] '{name}' consultado antes de Comenzar(). " +
                                 "Devuelve cero hasta que la canción arranque.", this);
                yaAvise = true;
            }
            return 0.0;
        }
        return tempo.SegundosABeats(dsp - dspDeArranque);
    }

    /// Beat actual. Negativo durante la cuenta regresiva.
    public double BeatActual() => BeatEn(AudioSettings.dspTime);

    public MusicalTime.Posicion PosicionActual() =>
        MusicalTime.Descomponer(BeatActual(), pulsosPorCompas);

    /// Instante del reloj DSP en que cae un beat. Lo usa el beatmap para agendar notas.
    public double DspDelBeat(double beat) => dspDeArranque + tempo.BeatsASegundos(beat);
}
