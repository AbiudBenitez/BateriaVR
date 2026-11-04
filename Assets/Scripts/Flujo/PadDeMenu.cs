using TMPro;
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

    [SerializeField, Tooltip("A QUÉ se refiere la acción, cuando hace falta decirlo: qué pista " +
                             "pide este pad del selector. Los pads que no eligen entre varias " +
                             "cosas lo dejan en cero y nadie lo mira.")]
    int dato;

    TMP_Text rotulo;

    void Awake()
    {
        rotulo = GetComponentInChildren<TMP_Text>(true);
        if (rotulo == null)
            Debug.LogError($"[PadDeMenu] '{name}' no tiene rotulo: el pad se veria sin texto " +
                           "y nadie sabria que opcion es.", this);
        else
            rotulo.text = etiqueta;
    }

    public EstadoApp.Evento Accion => accion;
    public string Etiqueta => etiqueta;

    /// A qué se refiere la acción. Ver el campo.
    public int Dato => dato;

    /// Cambia la opción en caliente. Los pads de resultados son los mismos de arriba con otra
    /// etiqueta: construir tres más para dos opciones sería geometría duplicada que habría que
    /// mantener cuadrada a mano.
    public void Reasignar(EstadoApp.Evento nueva, string texto, int cual = 0)
    {
        accion = nueva;
        etiqueta = texto;
        dato = cual;

        // EL ROTULO TAMBIEN. Sin esto se cambiaba una cadena que nadie leia: los pads seguian
        // diciendo TUTORIAL, TOCAR y SALIR en la pantalla de resultados, mientras sus acciones
        // eran OTRA VEZ y MENU. Golpear el que decia SALIR llevaba al menu, que es exactamente
        // lo que se reporto: "le di a salir y me salio el de tocar".
        if (rotulo != null) rotulo.text = texto;
    }
}
