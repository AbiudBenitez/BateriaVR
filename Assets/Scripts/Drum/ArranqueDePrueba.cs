using UnityEngine;

/// Temporal: arranca el juego al entrar en play para poder probarlo sin menús.
///
/// Se retira cuando el flujo de la aplicación llame a Comenzar() desde la pantalla previa.
public sealed class ArranqueDePrueba : MonoBehaviour
{
    [SerializeField, Tooltip("Si hay spawner, se arranca él: el spawner arranca el reloj por " +
                             "dentro después de preparar las notas. Arrancar el reloj por " +
                             "separado dejaría las notas colocadas contra un origen distinto.")]
    NoteSpawner spawner;

    [SerializeField, Tooltip("Respaldo para escenas sin juego, como Cap08_Reloj.")]
    MusicalClock reloj;

    void Start()
    {
        if (spawner != null) { spawner.Comenzar(); return; }
        if (reloj != null)   { reloj.Comenzar();   return; }
        Debug.LogError($"[ArranqueDePrueba] '{name}' no tiene ni spawner ni reloj.", this);
    }
}
