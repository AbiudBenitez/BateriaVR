using UnityEngine;

/// Temporal: arranca el reloj al entrar en play para poder probarlo sin menús.
///
/// Se retira cuando el flujo de la aplicación llame a MusicalClock.Comenzar() desde donde
/// corresponda, que será la pantalla previa al juego.
public sealed class ArranqueDePrueba : MonoBehaviour
{
    [SerializeField] MusicalClock reloj;

    void Start()
    {
        if (reloj != null) reloj.Comenzar();
        else Debug.LogError($"[ArranqueDePrueba] '{name}' no tiene reloj asignado.", this);
    }
}
