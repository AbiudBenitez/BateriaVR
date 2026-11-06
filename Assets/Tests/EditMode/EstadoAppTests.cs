using NUnit.Framework;

/// La tabla de transiciones. Es aritmetica sobre dos enums: no sabe de escena ni de visor.
public class EstadoAppTests
{
    [Test]
    public void DelMenuSeVaAElegirCancion()
    {
        // CAMBIO DEL 3-NOV: antes TOCAR arrancaba la unica pista. Con cuatro importadas,
        // lleva al selector y es el selector el que arranca una.
        Assert.AreEqual(EstadoApp.Estado.Seleccion,
            EstadoApp.Siguiente(EstadoApp.Estado.Menu, EstadoApp.Evento.PedirTocar));
    }

    [Test]
    public void LaBienvenidaSaleAlTutorialOAlMenu()
    {
        // SALE POR DOS EVENTOS DISTINTOS, no por uno. La regla que decide -si el tutorial ya
        // se vio- es la unica del sistema que depende de algo externo a la tabla, y vive
        // aislada en Arranque(bool). Un evento "Listo" unico obligaria a meter ese bool dentro
        // de Siguiente, y la tabla dejaria de ser datos.
        Assert.AreEqual(EstadoApp.Estado.Tutorial,
            EstadoApp.Siguiente(EstadoApp.Estado.Bienvenida, EstadoApp.Evento.PedirTutorial));
        Assert.AreEqual(EstadoApp.Estado.Menu,
            EstadoApp.Siguiente(EstadoApp.Estado.Bienvenida, EstadoApp.Evento.PedirMenu));
    }

    [Test]
    public void DeLaBienvenidaNoSeSaltaDirectoAJugar()
    {
        Assert.AreEqual(EstadoApp.Estado.Bienvenida,
            EstadoApp.Siguiente(EstadoApp.Estado.Bienvenida, EstadoApp.Evento.PedirCancion),
            "La cortinilla todavia esta cerrada: arrancar la cancion detras del negro agendaria "
            + "la pista contra un origen que el jugador no ha visto empezar.");
    }

    [Test]
    public void DelMenuSeLlegaAInformacionYAModoLibre()
    {
        Assert.AreEqual(EstadoApp.Estado.Info,
            EstadoApp.Siguiente(EstadoApp.Estado.Menu, EstadoApp.Evento.PedirInfo));
        Assert.AreEqual(EstadoApp.Estado.Libre,
            EstadoApp.Siguiente(EstadoApp.Estado.Menu, EstadoApp.Evento.PedirLibre));
    }

    [Test]
    public void InformacionSeleccionYLibreVuelvenAlMenu()
    {
        // Es la forma del encierro que de verdad ocurre: una pantalla nueva sin salida.
        foreach (var e in new[] { EstadoApp.Estado.Info, EstadoApp.Estado.Seleccion,
                                  EstadoApp.Estado.Libre })
            Assert.AreEqual(EstadoApp.Estado.Menu,
                EstadoApp.Siguiente(e, EstadoApp.Evento.PedirMenu),
                $"De {e} no se vuelve al menu.");
    }

    [Test]
    public void ElSelectorArrancaLaCancion()
    {
        Assert.AreEqual(EstadoApp.Estado.Tocando,
            EstadoApp.Siguiente(EstadoApp.Estado.Seleccion, EstadoApp.Evento.PedirCancion));
    }

    [Test]
    public void ModoLibreNoSePuedePedirMientrasSeToca()
    {
        // Mismo motivo que PedirMenu: la sesion incompleta ensuciaria QT.8. El modo libre es
        // la via legitima para tocar sin ser medido, pero se elige ANTES, no a mitad.
        Assert.AreEqual(EstadoApp.Estado.Tocando,
            EstadoApp.Siguiente(EstadoApp.Estado.Tocando, EstadoApp.Evento.PedirLibre));
    }

    [Test]
    public void DelMenuSeVuelveAlTutorial()
    {
        Assert.AreEqual(EstadoApp.Estado.Tutorial,
            EstadoApp.Siguiente(EstadoApp.Estado.Menu, EstadoApp.Evento.PedirTutorial));
    }

    [Test]
    public void ElTutorialTerminaEnElMenu()
    {
        Assert.AreEqual(EstadoApp.Estado.Menu,
            EstadoApp.Siguiente(EstadoApp.Estado.Tutorial, EstadoApp.Evento.TutorialTerminado));
    }

    [Test]
    public void LaCancionTerminaEnLosResultados()
    {
        Assert.AreEqual(EstadoApp.Estado.Resultados,
            EstadoApp.Siguiente(EstadoApp.Estado.Tocando, EstadoApp.Evento.CancionTerminada));
    }

    [Test]
    public void DesdeLosResultadosSePuedeRepetirOVolver()
    {
        Assert.AreEqual(EstadoApp.Estado.Tocando,
            EstadoApp.Siguiente(EstadoApp.Estado.Resultados, EstadoApp.Evento.PedirOtraVez));
        Assert.AreEqual(EstadoApp.Estado.Menu,
            EstadoApp.Siguiente(EstadoApp.Estado.Resultados, EstadoApp.Evento.PedirMenu));
    }

    [Test]
    public void NoSeSaleDeLaPartidaAlMenu()
    {
        Assert.AreEqual(EstadoApp.Estado.Tocando,
            EstadoApp.Siguiente(EstadoApp.Estado.Tocando, EstadoApp.Evento.PedirMenu),
            "Salirse a mitad daria una sesion incompleta que ensuciaria los datos de QT.8. "
            + "Quien tenga que parar se quita el visor: OnApplicationPause ya vuelca.");
    }

    [Test]
    public void UnEventoQueNoAplicaDejaElEstadoComoEstaba()
    {
        Assert.AreEqual(EstadoApp.Estado.Menu,
            EstadoApp.Siguiente(EstadoApp.Estado.Menu, EstadoApp.Evento.CancionTerminada),
            "Un evento fuera de lugar no puede mover el flujo: asi es como alguien acaba en "
            + "una pantalla desde la que no hay salida.");
    }

    [Test]
    public void ElArranqueDependeDeSiElTutorialSeVio()
    {
        Assert.AreEqual(EstadoApp.Estado.Tutorial, EstadoApp.Arranque(tutorialVisto: false));
        Assert.AreEqual(EstadoApp.Estado.Menu, EstadoApp.Arranque(tutorialVisto: true));
    }

    [Test]
    public void CadaEstadoTieneAlMenosUnaSalida()
    {
        foreach (EstadoApp.Estado e in System.Enum.GetValues(typeof(EstadoApp.Estado)))
        {
            if (e == EstadoApp.Estado.Saliendo) continue;   // es terminal a proposito
            bool sale = false;
            foreach (EstadoApp.Evento v in System.Enum.GetValues(typeof(EstadoApp.Evento)))
                if (EstadoApp.Siguiente(e, v) != e) { sale = true; break; }
            Assert.IsTrue(sale, $"Del estado {e} no se sale por ningun evento: quien llegue "
                                + "ahi se queda encerrado.");
        }
    }

    [Test]
    public void LosNUMEROSDeLosEventosNoCambianNUNCA()
    {
        // ESTA PRUEBA EXISTE PORQUE EL DEFECTO YA OCURRIO, en el commit que anadio PedirRitmo.
        //
        // PadDeMenu guarda su accion como el NUMERO del miembro del enum, y la escena lleva doce
        // pads con un numero dentro. Al insertar PedirRitmo entre PedirLibre y PedirCancion, los
        // de despues se corrieron: el pad que decia SALIR -guardado como 6- paso a significar
        // PedirCancion, y el MENU del modo libre -guardado como 9- paso a PedirOtraVez.
        //
        // Nada cambia de aspecto: los pads se ven iguales, dicen lo mismo y hacen otra cosa. Es
        // el defecto que este proyecto ya pago con otra causa: "le di a salir y me salio el de
        // tocar". Lo atrapo una prueba de escena, que es tarde y poco claro; esto lo atrapa aqui
        // y dice exactamente que paso.
        //
        // SI ESTA PRUEBA SE PONE ROJA, la respuesta casi nunca es cambiar el numero: es mover el
        // miembro nuevo AL FINAL del enum. Cambiar el numero significa reasignar a mano la accion
        // de cada pad de la escena.
        Assert.AreEqual(0, (int)EstadoApp.Evento.TutorialTerminado);
        Assert.AreEqual(1, (int)EstadoApp.Evento.PedirTutorial);
        Assert.AreEqual(2, (int)EstadoApp.Evento.PedirTocar);
        Assert.AreEqual(3, (int)EstadoApp.Evento.PedirInfo);
        Assert.AreEqual(4, (int)EstadoApp.Evento.PedirLibre);
        Assert.AreEqual(5, (int)EstadoApp.Evento.PedirCancion);
        Assert.AreEqual(6, (int)EstadoApp.Evento.PedirSalir);
        Assert.AreEqual(7, (int)EstadoApp.Evento.CancionTerminada);
        Assert.AreEqual(8, (int)EstadoApp.Evento.PedirOtraVez);
        Assert.AreEqual(9, (int)EstadoApp.Evento.PedirMenu);
        Assert.AreEqual(10, (int)EstadoApp.Evento.PedirRitmo);
    }

    // ------------------------------------------------- el selector, que son dos pantallas
    [Test]
    public void DelSelectorSeVaAElegirVelocidad()
    {
        Assert.AreEqual(EstadoApp.Estado.Velocidad,
            EstadoApp.Siguiente(EstadoApp.Estado.Seleccion, EstadoApp.Evento.PedirRitmo));
    }

    [Test]
    public void DeLaVelocidadSeVaATocar()
    {
        Assert.AreEqual(EstadoApp.Estado.Tocando,
            EstadoApp.Siguiente(EstadoApp.Estado.Velocidad, EstadoApp.Evento.PedirCancion));
    }

    [Test]
    public void ElSelectorSIGUEAceptandoIrDirectoATocar()
    {
        // Un ritmo con una sola velocidad no abre la segunda pantalla: preguntar entre una
        // opcion es pedir un golpe para no decidir nada. Ese caso salta directo a tocar, y es
        // tambien el camino de cuando el catalogo esta vacio.
        Assert.AreEqual(EstadoApp.Estado.Tocando,
            EstadoApp.Siguiente(EstadoApp.Estado.Seleccion, EstadoApp.Evento.PedirCancion));
    }

    [Test]
    public void DeLasDosPantallasDelSelectorSeVuelveAlMenu()
    {
        foreach (var pantalla in new[] { EstadoApp.Estado.Seleccion, EstadoApp.Estado.Velocidad })
            Assert.AreEqual(EstadoApp.Estado.Menu,
                EstadoApp.Siguiente(pantalla, EstadoApp.Evento.PedirMenu),
                $"De {pantalla} no se vuelve al menu.");
    }

    [Test]
    public void LaVelocidadNoVuelveUnPasoATRAS()
    {
        // DECISION, NO OLVIDO. MENU significa lo mismo en todas las pantallas de la aplicacion
        // -lo sujeta OpcionesDeMenuTests-, asi que un pad que aqui volviera a la pantalla
        // anterior seria la misma palabra haciendo dos cosas. Quien se equivoco de ritmo vuelve
        // al menu y entra otra vez: dos golpes, ninguna palabra ambigua.
        Assert.AreNotEqual(EstadoApp.Estado.Seleccion,
            EstadoApp.Siguiente(EstadoApp.Estado.Velocidad, EstadoApp.Evento.PedirMenu));
    }

    [Test]
    public void NoSeEntraAlSelectorDesdeLaCancionNiDesdeElModoLibre()
    {
        // Lo mismo que ya valia para Tocando: una sesion a medias ensucia los datos de QT.8.
        foreach (var evento in new[] { EstadoApp.Evento.PedirRitmo, EstadoApp.Evento.PedirCancion })
        {
            Assert.AreEqual(EstadoApp.Estado.Tocando,
                EstadoApp.Siguiente(EstadoApp.Estado.Tocando, evento));
            Assert.AreEqual(EstadoApp.Estado.Libre,
                EstadoApp.Siguiente(EstadoApp.Estado.Libre, evento));
        }
    }
}
