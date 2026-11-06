/// Los estados de la aplicación y las reglas para pasar de uno a otro.
///
/// LAS TRANSICIONES SON DATOS, NO CONDICIONALES REPARTIDOS. Una tabla se prueba entera sin
/// escena, se lee de un vistazo, y un estado olvidado se ve como un hueco. Repartida en `if`
/// por varios componentes, el mismo olvido solo aparece cuando alguien se queda encerrado en
/// una pantalla durante una prueba con usuarios.
public static class EstadoApp
{
    /// En qué pantalla está la aplicación.
    ///
    /// ESTE ORDEN SÍ ES LIBRE, al contrario que el de `Evento`: nada serializa un `Estado`. El
    /// único que lo guarda es `FlujoApp`, en un campo privado que no se escribe en la escena, así
    /// que los miembros pueden ir donde se lean mejor —en el orden del recorrido.
    public enum Estado
    {
        Bienvenida,
        Tutorial,
        Menu,
        Info,
        Seleccion,

        /// La segunda pantalla del selector: qué tan rápido.
        ///
        /// EL SELECTOR SON DOS PASOS Y NO UNO porque hay doce pistas y cinco plazas de pad. Las
        /// doce son cuatro ritmos por tres tempos, así que partirlo en «qué ritmo» y «qué tan
        /// rápido» deja los dos pasos en cuatro opciones o menos, y de paso convierte el tempo
        /// en lo que de verdad es: la dificultad del mismo ejercicio.
        ///
        /// Paginar los doce habría dado dos pantallas de lo mismo donde la segunda no se
        /// descubre si nadie la busca.
        Velocidad,

        Libre,
        Tocando,
        Resultados,
        Saliendo,
    }

    /// Lo que puede pedir el jugador.
    ///
    /// LOS MIEMBROS NUEVOS VAN AL FINAL. SIEMPRE. Esto se serializa: `PadDeMenu` guarda su acción
    /// como el NÚMERO del miembro, y la escena lleva doce pads con un número dentro. Insertar un
    /// miembro en medio corre todos los de después, y entonces cada pad empieza a hacer lo del
    /// evento siguiente sin que nada cambie de aspecto.
    ///
    /// NO ES HIPOTÉTICO. Al añadir `PedirRitmo` entre `PedirLibre` y `PedirCancion`, el pad que
    /// decía SALIR -guardado como 6- pasó a significar `PedirCancion`, y el MENÚ del modo libre
    /// -guardado como 9- pasó a `PedirOtraVez`. Es exactamente el defecto que este proyecto ya
    /// pagó una vez con otra causa: «le di a salir y me salió el de tocar».
    ///
    /// Lo atrapó una prueba de escena, y para que se atrape antes y más claro hay otra que fija
    /// los números uno a uno: ver `EstadoAppTests`.
    public enum Evento
    {
        TutorialTerminado,
        PedirTutorial,
        PedirTocar,
        PedirInfo,
        PedirLibre,
        PedirCancion,
        PedirSalir,
        CancionTerminada,
        PedirOtraVez,
        PedirMenu,

        /// Se eligió un ritmo y falta elegir a qué velocidad.
        ///
        /// ES UN EVENTO APARTE Y NO `PedirCancion` CON OTRO DATO. Los dos llevan un número y los
        /// dos salen del mismo pad golpeado, así que distinguirlos por el dato obligaría a mirar
        /// en qué estado estamos para saber qué significa ese número: el dato pasaría a querer
        /// decir dos cosas y la tabla dejaría de leerse sola.
        ///
        /// ESTÁ AL FINAL PORQUE ESO ES LA REGLA, y se aprendió rompiéndola: ver arriba.
        PedirRitmo,
    }

    /// El estado inicial. Es la única regla que depende de algo externo.
    public static Estado Arranque(bool tutorialVisto)
        => tutorialVisto ? Estado.Menu : Estado.Tutorial;

    /// A dónde lleva un evento desde un estado. Si el evento no aplica, devuelve el mismo
    /// estado: un evento fuera de lugar no puede mover el flujo.
    public static Estado Siguiente(Estado actual, Evento evento)
    {
        switch (actual)
        {
            case Estado.Bienvenida:
                // SALE POR DOS EVENTOS, no por uno. La regla que decide -si el tutorial ya se
                // vio- es la única del sistema que depende de algo externo a la tabla y vive
                // aislada en Arranque(bool). Un evento "Listo" único obligaría a meter ese bool
                // aquí dentro, y la tabla dejaría de ser datos.
                switch (evento)
                {
                    case Evento.PedirTutorial: return Estado.Tutorial;
                    case Evento.PedirMenu:     return Estado.Menu;
                    default:                   return actual;
                }

            case Estado.Tutorial:
                return evento == Evento.TutorialTerminado ? Estado.Menu : actual;

            case Estado.Menu:
                // PedirTocar ya no arranca la pista: lleva al selector. Antes había una sola
                // pista importada; ahora hay cuatro, y es el selector el que arranca una.
                switch (evento)
                {
                    case Evento.PedirTutorial: return Estado.Tutorial;
                    case Evento.PedirTocar:    return Estado.Seleccion;
                    case Evento.PedirInfo:     return Estado.Info;
                    case Evento.PedirLibre:    return Estado.Libre;
                    case Evento.PedirSalir:    return Estado.Saliendo;
                    default:                   return actual;
                }

            case Estado.Info:
                return evento == Evento.PedirMenu ? Estado.Menu : actual;

            case Estado.Seleccion:
                switch (evento)
                {
                    case Evento.PedirRitmo: return Estado.Velocidad;

                    // SIGUE ACEPTANDO `PedirCancion` a propósito. Un ritmo con un solo tempo no
                    // abre la segunda pantalla: preguntar entre una opción es pedir un golpe
                    // para no decidir nada. Ese caso salta directo a tocar.
                    case Evento.PedirCancion: return Estado.Tocando;

                    case Evento.PedirMenu:    return Estado.Menu;
                    default:                  return actual;
                }

            case Estado.Velocidad:
                switch (evento)
                {
                    case Evento.PedirCancion: return Estado.Tocando;

                    // VUELVE AL MENÚ Y NO AL PASO ANTERIOR. MENÚ significa lo mismo en todas las
                    // pantallas de la aplicación, y eso está sujeto por una prueba: un pad que
                    // en esta pantalla volviera un paso atrás sería la misma palabra haciendo
                    // dos cosas, que es el defecto que este proyecto ya pagó.
                    case Evento.PedirMenu:    return Estado.Menu;

                    default:                  return actual;
                }

            case Estado.Libre:
                return evento == Evento.PedirMenu ? Estado.Menu : actual;

            case Estado.Tocando:
                // NO hay salida al menú NI a modo libre a mitad de canción. Una sesión incompleta
                // ensuciaría los datos de QT.8, donde lo que se compara entre participantes es la
                // misma pista tocada entera. El modo libre es la vía legítima para tocar sin ser
                // medido, pero se elige ANTES, no a mitad.
                return evento == Evento.CancionTerminada ? Estado.Resultados : actual;

            case Estado.Resultados:
                switch (evento)
                {
                    case Evento.PedirOtraVez: return Estado.Tocando;
                    case Evento.PedirMenu:    return Estado.Menu;
                    default:                  return actual;
                }

            default:
                return actual;      // Saliendo es terminal
        }
    }
}
