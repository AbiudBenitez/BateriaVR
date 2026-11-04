using UnityEngine;

/// Traduce un golpe en un pad de menú al evento que pide.
///
/// Es un DrumHitSink: se engancha al flujo de golpes que ya existe en vez de duplicarlo.
public sealed class MenuPads : DrumHitSink
{
    [SerializeField, Tooltip("Segundos de espera tras una opción antes de aceptar otra. Un " +
                             "rebote de la baqueta sobre el mismo pad son dos golpes, y el " +
                             "segundo llegaría cuando el estado ya cambió.")]
    float antirrebote = 0.6f;

    float proximoAceptado;

    /// El evento, Y A QUÉ SE REFIERE.
    ///
    /// EL DATO VIAJA CON EL EVENTO porque `PedirCancion` sin él no dice nada: cuatro pads piden
    /// lo mismo y lo que los distingue es cuál pista. Resolverlo mirando el pad desde FlujoApp
    /// obligaría al flujo a conocer los pads uno a uno, que es justo lo que esta clase existe
    /// para evitar.
    public event System.Action<EstadoApp.Evento, int> Pedido;

    public override void Handle(in DrumHit hit)
    {
        if (hit.Pad == null) return;

        // Las demostraciones del tutorial no eligen opciones de menú. Es la misma regla que ya
        // siguen el conductor del tutorial, el marcador y la sonda de latencia: todo destino
        // que MIDA o DECIDA filtra por mano.
        if (!HapticSink.VieneDeUnaMano(hit.Hand)) return;

        var opcion = hit.Pad.GetComponent<PadDeMenu>();
        if (opcion == null) return;

        if (Time.unscaledTime < proximoAceptado) return;
        proximoAceptado = Time.unscaledTime + antirrebote;

        Debug.Log($"[MenuPads] {opcion.Etiqueta} -> {opcion.Accion} ({opcion.Dato})", this);
        Pedido?.Invoke(opcion.Accion, opcion.Dato);
    }
}
