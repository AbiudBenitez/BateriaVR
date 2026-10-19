using UnityEngine;

/// Marca un DrumPad como opción de menú.
///
/// El pad es un DrumPad normal: lo detecta el mismo StickTracker, suena por el mismo DrumVoice
/// y se ilumina con el mismo DestelloPad. No hay interacción nueva que aprender ni que
/// enseñar, y el jugador ya sabe hacerlo desde el primer segundo del tutorial.
[RequireComponent(typeof(DrumPad))]
public sealed class PadDeMenu : MonoBehaviour
{
    [SerializeField, Tooltip("Qué pide este pad al golpearlo.")]
    EstadoApp.Evento accion = EstadoApp.Evento.PedirTocar;

    [SerializeField, Tooltip("Lo que se lee sobre el pad.")]
    string etiqueta = "TOCAR";

    public EstadoApp.Evento Accion => accion;
    public string Etiqueta => etiqueta;

    /// Cambia la opción en caliente. Los pads de resultados son los mismos de arriba con otra
    /// etiqueta: construir tres más para dos opciones sería geometría duplicada que habría que
    /// mantener cuadrada a mano.
    public void Reasignar(EstadoApp.Evento nueva, string texto)
    {
        accion = nueva;
        etiqueta = texto;
    }
}
