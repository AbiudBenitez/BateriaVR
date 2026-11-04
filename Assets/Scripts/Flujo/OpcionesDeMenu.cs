/// Qué dice y qué pide cada pad de la fila, en cada estado.
///
/// ES UNA TABLA Y NO UNA CADENA DE `if`, por la misma razón que `EstadoApp`: así se puede
/// comprobar sin montar una escena que ninguna opción miente. Y «mentir» aquí tiene un caso
/// concreto, ya ocurrido: los pads de la pantalla de resultados seguían diciendo TUTORIAL, TOCAR
/// y SALIR mientras sus acciones eran OTRA VEZ y MENÚ, así que golpear el que decía SALIR
/// llevaba al menú. El reporte fue literal: «le di a salir y me salió el de tocar».
///
/// LA FILA SON CINCO PLAZAS FIJAS, de izquierda a derecha, y un estado que usa menos deja las
/// demás apagadas. Las plazas no se recolocan: el pad que está a −28° sigue estando a −28° en
/// todos los estados, y lo único que cambia es su rótulo y su acción. Mover los pads según
/// cuántos haga falta obligaría a reaprender dónde está cada cosa en cada pantalla, y los pads
/// son objetos físicos en el espacio: el jugador los localiza con el cuerpo, no leyendo.
///
/// POR QUÉ LOS DOS DE RESULTADOS VAN A ±28 Y NO A ±56. Son los vecinos del centro, donde estaba
/// mirando el jugador cuando acabó la canción. Los extremos obligan a girar para encontrar una
/// opción que no se esperaba.
public static class OpcionesDeMenu
{
    /// Plazas de la fila. Cambiar esto obliga a cambiar la geometría en `ConstruirMenu`.
    public const int Plazas = 5;

    /// Lo que ofrece una plaza. `Etiqueta` nula o vacía significa PLAZA APAGADA.
    public struct Opcion
    {
        public EstadoApp.Evento Evento;
        public string Etiqueta;

        public bool Hay => !string.IsNullOrEmpty(Etiqueta);
    }

    static Opcion Nada => new Opcion();

    static Opcion Da(EstadoApp.Evento evento, string etiqueta)
        => new Opcion { Evento = evento, Etiqueta = etiqueta };

    /// La fila para ese estado: siempre `Plazas` entradas, de izquierda a derecha.
    ///
    /// Un estado que no usa la fila devuelve las cinco apagadas, y eso NO es un caso raro: el
    /// tutorial, el modo libre y la canción son estados donde la fila estorba. El modo libre
    /// tiene su propia salida, que cuelga del kit y no de aquí.
    public static Opcion[] De(EstadoApp.Estado estado)
    {
        var fila = new Opcion[Plazas];

        switch (estado)
        {
            case EstadoApp.Estado.Menu:
                fila[0] = Da(EstadoApp.Evento.PedirTutorial, "TUTORIAL");
                fila[1] = Da(EstadoApp.Evento.PedirInfo, "INFO");
                fila[2] = Da(EstadoApp.Evento.PedirTocar, "TOCAR");
                fila[3] = Da(EstadoApp.Evento.PedirLibre, "LIBRE");
                fila[4] = Da(EstadoApp.Evento.PedirSalir, "SALIR");
                break;

            case EstadoApp.Estado.Info:
                // UNA SOLA SALIDA, EN EL CENTRO. La pantalla de información se lee de frente, y
                // la única cosa que se puede hacer desde ella es volver: ponerla donde ya está
                // la mirada evita buscar un pad mientras se lee.
                fila[2] = Da(EstadoApp.Evento.PedirMenu, "MENÚ");
                break;

            case EstadoApp.Estado.Seleccion:
                // PROVISIONAL: el selector de canciones es trabajo aparte. Hasta que exista, el
                // estado se cruza solo —ver FlujoApp— y esta salida es la red por si alguien
                // llega aquí y se queda: un estado sin salida visible es la forma del encierro
                // que de verdad ocurre.
                fila[2] = Da(EstadoApp.Evento.PedirMenu, "MENÚ");
                break;

            case EstadoApp.Estado.Resultados:
                fila[1] = Da(EstadoApp.Evento.PedirOtraVez, "OTRA VEZ");
                fila[3] = Da(EstadoApp.Evento.PedirMenu, "MENÚ");
                break;
        }

        return fila;
    }

    /// Si ese estado usa la fila de pads.
    public static bool UsaLaFila(EstadoApp.Estado estado)
    {
        foreach (var o in De(estado))
            if (o.Hay) return true;
        return false;
    }
}
