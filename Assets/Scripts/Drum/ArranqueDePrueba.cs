using UnityEngine;

/// Arranca el juego al entrar en play, para poder probarlo sin menús.
///
/// PUEDE QUEDARSE ESPERANDO UNA SEÑAL. Sin esa espera el tutorial era invisible: arrancaba a
/// la vez que la canción, sus demostraciones se mezclaban con las notas que ya caían y el
/// jugador no distinguía una cosa de la otra. Se probó tres veces en el visor y las tres
/// parecía que el tutorial no existía.
///
/// Quien da la señal es el tutorial, no al revés: este componente vive en el ensamblado Drum,
/// que no puede conocer al de Tutorial porque ese ya depende de él. Invertir la llamada evita
/// la dependencia circular y además deja el juego indiferente a QUIÉN le da el arranque.
///
/// Se retira cuando el flujo de la aplicación llame a Arrancar() desde la pantalla previa.
public sealed class ArranqueDePrueba : MonoBehaviour
{
    [SerializeField, Tooltip("Si hay spawner, se arranca él: el spawner arranca el reloj por " +
                             "dentro después de preparar las notas. Arrancar el reloj por " +
                             "separado dejaría las notas colocadas contra un origen distinto.")]
    NoteSpawner spawner;

    [SerializeField, Tooltip("Respaldo para escenas sin juego, como Cap08_Reloj.")]
    MusicalClock reloj;

    [SerializeField, Tooltip("Si está marcado, el juego NO arranca solo: espera a que alguien " +
                             "llame a Arrancar(). Lo marca el cableador del tutorial.")]
    bool esperarSenal;

    bool arrancado;

    void Start()
    {
        if (esperarSenal)
        {
            Debug.Log("[ArranqueDePrueba] Esperando señal para arrancar el juego.", this);
            return;
        }
        Arrancar();
    }

    /// Arranca el juego. Es idempotente: llamarlo dos veces no reinicia nada.
    ///
    /// Idempotente a propósito. Si el tutorial se interrumpe y además termina, o si alguien
    /// añade otra vía de arranque, una segunda llamada reiniciaría la canción a mitad y el
    /// reloj musical perdería su origen.
    public void Arrancar()
    {
        if (arrancado) return;
        arrancado = true;

        if (spawner != null) { spawner.Comenzar(); return; }
        if (reloj != null)   { reloj.Comenzar();   return; }
        Debug.LogError($"[ArranqueDePrueba] '{name}' no tiene ni spawner ni reloj.", this);
    }
}
