/// Los estados de la aplicación y las reglas para pasar de uno a otro.
///
/// LAS TRANSICIONES SON DATOS, NO CONDICIONALES REPARTIDOS. Una tabla se prueba entera sin
/// escena, se lee de un vistazo, y un estado olvidado se ve como un hueco. Repartida en `if`
/// por varios componentes, el mismo olvido solo aparece cuando alguien se queda encerrado en
/// una pantalla durante una prueba con usuarios.
public static class EstadoApp
{
    public enum Estado
    {
        Bienvenida,
        Tutorial,
        Menu,
        Info,
        Seleccion,
        Libre,
        Tocando,
        Resultados,
        Saliendo,
    }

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
                    case Evento.PedirCancion: return Estado.Tocando;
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
