using UnityEngine;

/// Comprueba que el reloj musical no deriva respecto del audio que realmente suena.
///
/// Las pruebas EditMode verifican la aritmética; no pueden verificar que el reloj siga
/// pegado a la canción durante tres minutos en el visor. Eso solo se ve con audio sonando.
///
/// Compara dos relojes que deberían coincidir: la posición que el reloj musical calcula a
/// partir de dspTime, y la posición real de reproducción del AudioSource. Si divergen, hay
/// deriva.
public sealed class ClockProbe : MonoBehaviour
{
    [SerializeField] MusicalClock reloj;
    [SerializeField] AudioSource musica;

    [SerializeField, Tooltip("Cada cuántos segundos se compara. No hace falta más: la deriva " +
                             "que importa se acumula a lo largo de minutos.")]
    float intervalo = 5f;

    float siguiente;
    double desvioMaximo;

    void Update()
    {
        if (reloj == null || musica == null || !reloj.Sonando) return;
        if (!musica.isPlaying) return;
        if (Time.unscaledTime < siguiente) return;
        siguiente = Time.unscaledTime + intervalo;

        // Posición según el reloj musical, en segundos de canción.
        double segunReloj = reloj.Tempo.BeatsASegundos(reloj.BeatActual());

        // Posición real de reproducción, leída del propio AudioSource.
        double segunAudio = (double)musica.timeSamples / musica.clip.frequency;

        double desvio = segunReloj - segunAudio;
        if (Mathf.Abs((float)desvio) > Mathf.Abs((float)desvioMaximo)) desvioMaximo = desvio;

        Debug.Log($"[ClockProbe] reloj={segunReloj:F3}s  audio={segunAudio:F3}s  " +
                  $"desvío={desvio * 1000.0:+0.0;-0.0} ms  " +
                  $"máximo={desvioMaximo * 1000.0:+0.0;-0.0} ms");
    }
}
