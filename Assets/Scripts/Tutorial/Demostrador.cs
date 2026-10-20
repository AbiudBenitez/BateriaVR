using System.Collections;
using UnityEngine;
using UnityEngine.XR;

/// Produce las demostraciones del tutorial.
///
/// NO dibuja ni suena por su cuenta: construye un DrumHit y lo pasa por el MISMO fanout que
/// recorre un golpe del jugador. Tres consecuencias, y las tres importan:
///
///   1. Suena, se ilumina y responde exactamente igual que al jugar, así que lo que el usuario
///      aprende ES lo que va a hacer.
///   2. La demostración no puede desincronizarse del juego, porque no hay copia que mantener.
///      Un tutorial que enseña algo que el juego ya no hace es peor que no tener tutorial.
///   3. Marcar XRNode.Head hace que HapticSink lo ignore. Si vibrara, el usuario sentiría que
///      ha golpeado él.
public sealed class Demostrador : MonoBehaviour
{
    [SerializeField, Tooltip("El fanout por el que viajan los golpes reales.")]
    DrumHitFanout fanout;

    [SerializeField, Tooltip("Margen sobre dspTime al agendar, en segundos. La voz se agenda, " +
                             "no se dispara: es la misma regla que el resto del proyecto.")]
    double margen = 0.05;

    [SerializeField, Tooltip("Velocidad en m/s de cada intensidad, de suave a fuerte. Tienen " +
                             "que caer a cada lado de los umbrales del pad o la demostración " +
                             "sonaría con una intensidad distinta de la que pretende enseñar.")]
    float[] velocidades = { 0.6f, 1.8f, 3.6f };

    void Awake()
    {
        if (fanout == null)
            Debug.LogError($"[Demostrador] '{name}' no tiene fanout: las demostraciones no " +
                           "sonarian ni se verian, y no habria ningun aviso al ocurrir.", this);
    }

    /// Cuanto se adelanta la agenda del sonido respecto a ahora.
    ///
    /// Quien sincroniza una animacion con el sonido tiene que descontarlo de su espera, o el
    /// sonido cae despues de lo que se ve.
    public double Margen => margen;

    /// Un golpe demostrativo sobre un pad, con la intensidad pedida.
    ///
    /// Devuelve el instante DSP en que sonará. El paso del pulso lo necesita para saber
    /// cuándo esperar al usuario: sin ese dato tendría que suponerlo, y suponer el instante
    /// es justo lo que mete deriva en una medición de ritmo.
    public double Golpear(DrumPad pad, int intensidad)
    {
        if (fanout == null || pad == null) return 0.0;

        int i = Mathf.Clamp(intensidad - 1, 0, velocidades.Length - 1);
        float v = velocidades[i];

        double cuando = AudioSettings.dspTime + margen;
        var hit = new DrumHit(pad, v, cuando, pad.Center, XRNode.Head, intensidad);
        fanout.Handle(hit);
        return cuando;
    }

    /// Varios pads seguidos, con una separación en segundos entre golpes.
    public IEnumerator Secuencia(DrumPad[] pads, float separacion, int intensidad)
    {
        if (pads == null) yield break;

        foreach (var p in pads)
        {
            Golpear(p, intensidad);
            yield return new WaitForSeconds(separacion);
        }
    }
}
