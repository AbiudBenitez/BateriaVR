using NUnit.Framework;

/// La tabla de transiciones. Es aritmetica sobre dos enums: no sabe de escena ni de visor.
public class EstadoAppTests
{
    [Test]
    public void DelMenuSeVaAJugar()
    {
        Assert.AreEqual(EstadoApp.Estado.Tocando,
            EstadoApp.Siguiente(EstadoApp.Estado.Menu, EstadoApp.Evento.PedirTocar));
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
}
