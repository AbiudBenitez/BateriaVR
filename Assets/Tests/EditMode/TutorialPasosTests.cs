using NUnit.Framework;

/// Los pasos del tutorial son reglas sobre golpes: no saben de escena, de audio ni de visor,
/// y por eso se prueban sin nada de eso. Es la misma decisión que en HitJudge.
public class TutorialPasosTests
{
    static GolpeTutorial Golpe(string pieza = "Bombo",
                               int intensidad = HitIntensity.Medio,
                               HitJudge.Veredicto veredicto = HitJudge.Veredicto.Perfect)
        => new GolpeTutorial(pieza, intensidad, veredicto);

    [Test]
    public void PrimerGolpeEmpiezaIncompleto()
    {
        Assert.IsFalse(new PasoPrimerGolpe().Completo);
    }

    [Test]
    public void PrimerGolpeSeCompletaConCualquierGolpe()
    {
        var paso = new PasoPrimerGolpe();
        paso.Registrar(Golpe(pieza: "Tarola", intensidad: HitIntensity.Suave,
                             veredicto: HitJudge.Veredicto.Miss));
        Assert.IsTrue(paso.Completo, "Cualquier golpe debe bastar: el paso enseña que la punta "
                                     + "registra, no a acertar nada.");
    }

    [Test]
    public void ReiniciarDevuelveElPasoASuEstadoInicial()
    {
        var paso = new PasoPrimerGolpe();
        paso.Registrar(Golpe());
        paso.Reiniciar();
        Assert.IsFalse(paso.Completo);
    }

    static readonly string[] SeisPiezas =
        { "Bombo", "Tarola", "Tom1", "Tom2", "HiHat", "Ride" };

    [Test]
    public void RecorrerKitSeCompletaConLasSeisPiezasEnCualquierOrden()
    {
        var paso = new PasoRecorrerKit(SeisPiezas);
        foreach (var p in new[] { "Ride", "Bombo", "HiHat", "Tom2", "Tarola", "Tom1" })
        {
            Assert.IsFalse(paso.Completo, "No puede estar completo antes de las seis.");
            paso.Registrar(Golpe(pieza: p));
        }
        Assert.IsTrue(paso.Completo);
    }

    [Test]
    public void RecorrerKitNoDaPorBuenoRepetirLaMismaPieza()
    {
        var paso = new PasoRecorrerKit(SeisPiezas);
        for (int i = 0; i < 20; i++) paso.Registrar(Golpe(pieza: "Bombo"));
        Assert.IsFalse(paso.Completo, "El paso pide cobertura del kit, no repeticion.");
    }

    [Test]
    public void RecorrerKitIgnoraUnaPiezaQueNoEsDelKit()
    {
        var paso = new PasoRecorrerKit(SeisPiezas);
        foreach (var p in SeisPiezas) paso.Registrar(Golpe(pieza: p));
        paso.Registrar(Golpe(pieza: "Cencerro"));
        Assert.IsTrue(paso.Completo, "Una pieza desconocida no puede descompletar el paso.");
    }

    [Test]
    public void RecorrerKitCuentaLoQueFalta()
    {
        var paso = new PasoRecorrerKit(SeisPiezas);
        paso.Registrar(Golpe(pieza: "Bombo"));
        paso.Registrar(Golpe(pieza: "Tarola"));
        Assert.AreEqual(4, paso.Faltan, "Hace falta para que la demostracion insista solo en "
                                        + "las piezas que el usuario no ha tocado.");
    }

    [Test]
    public void SeguirPulsoSeCompletaConTresDeCuatroBuenos()
    {
        var paso = new PasoSeguirPulso(notas: 8, aciertosNecesarios: 3);
        paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Perfect));
        paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Miss));
        paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Good));
        Assert.IsFalse(paso.Completo);
        paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Perfect));
        Assert.IsTrue(paso.Completo);
    }

    [Test]
    public void SeguirPulsoCuentaGoodComoAcierto()
    {
        var paso = new PasoSeguirPulso(notas: 8, aciertosNecesarios: 3);
        for (int i = 0; i < 3; i++) paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Good));
        Assert.IsTrue(paso.Completo, "Good tiene que bastar: exigir Perfect mediria reflejos "
                                     + "despues de tres segundos de experiencia total.");
    }

    [Test]
    public void SeguirPulsoNoCuentaLosMiss()
    {
        var paso = new PasoSeguirPulso(notas: 8, aciertosNecesarios: 3);
        for (int i = 0; i < 10; i++) paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Miss));
        Assert.IsFalse(paso.Completo);
    }

    [Test]
    public void SeguirPulsoSeCierraCuandoElAcompanamientoTermina()
    {
        var paso = new PasoSeguirPulso(notas: 8, aciertosNecesarios: 3);
        for (int i = 0; i < 4; i++) paso.Registrar(Golpe(veredicto: HitJudge.Veredicto.Miss));
        Assert.IsFalse(paso.NotasAgotadas, "Cuatro golpes no agotan ocho notas. Contar golpes "
                                           + "cerraba el intento antes de que el usuario "
                                           + "hubiera intentado seguir el pulso.");

        paso.CerrarVentana();
        Assert.IsTrue(paso.NotasAgotadas, "Lo gobiernan los beats que sonaron, no los golpes.");
        Assert.IsFalse(paso.Completo);
    }

    [Test]
    public void SeguirPulsoIgnoraLosGolpesAOtrasPiezas()
    {
        // El paso anterior ensena a recorrer las siete piezas, asi que el usuario llega
        // entrenado para explorar. Contar esos golpes le quemaba el intento en dos segundos.
        var paso = new PasoSeguirPulso(notas: 8, aciertosNecesarios: 3, pieza: "Bombo");
        for (int i = 0; i < 20; i++)
            paso.Registrar(Golpe(pieza: "Crash", veredicto: HitJudge.Veredicto.Perfect));

        Assert.IsFalse(paso.NotasAgotadas, "Veinte golpes a otra pieza no gastan el intento.");
        Assert.IsFalse(paso.Completo, "Ni lo aprueban.");

        for (int i = 0; i < 3; i++)
            paso.Registrar(Golpe(pieza: "Bombo", veredicto: HitJudge.Veredicto.Good));
        Assert.IsTrue(paso.Completo);
    }

    [Test]
    public void ReiniciarDevuelveLaVentanaDelPulso()
    {
        // Sin esto el segundo intento arrancaba con la ventana ya cerrada y moria al instante.
        var paso = new PasoSeguirPulso(notas: 8, aciertosNecesarios: 3);
        paso.CerrarVentana();
        paso.Reiniciar();
        Assert.IsFalse(paso.NotasAgotadas);
    }

    [Test]
    public void IntensidadesExigeLosTresNiveles()
    {
        var paso = new PasoIntensidades();
        paso.Registrar(Golpe(intensidad: HitIntensity.Suave));
        paso.Registrar(Golpe(intensidad: HitIntensity.Medio));
        Assert.IsFalse(paso.Completo);
        paso.Registrar(Golpe(intensidad: HitIntensity.Fuerte));
        Assert.IsTrue(paso.Completo);
    }

    [Test]
    public void IntensidadesNoSeApruebaRepitiendoElMismoNivel()
    {
        var paso = new PasoIntensidades();
        for (int i = 0; i < 20; i++) paso.Registrar(Golpe(intensidad: HitIntensity.Fuerte));
        Assert.IsFalse(paso.Completo, "Golpear fuerte veinte veces no demuestra que se "
                                      + "controle la intensidad.");
    }

    [Test]
    public void IntensidadesAceptaLosNivelesEnCualquierOrden()
    {
        var paso = new PasoIntensidades();
        paso.Registrar(Golpe(intensidad: HitIntensity.Fuerte));
        paso.Registrar(Golpe(intensidad: HitIntensity.Suave));
        paso.Registrar(Golpe(intensidad: HitIntensity.Medio));
        Assert.IsTrue(paso.Completo);
    }

    [Test]
    public void IntensidadesDiceCualFalta()
    {
        var paso = new PasoIntensidades();
        paso.Registrar(Golpe(intensidad: HitIntensity.Suave));
        Assert.AreEqual(HitIntensity.Medio, paso.SiguienteQueFalta,
                        "La demostracion tiene que poder pedir el nivel concreto que falta.");
    }

    [Test]
    public void ElProgresoSoloSubeAlAportarAlgoNuevo()
    {
        var paso = new PasoRecorrerKit(SeisPiezas);

        paso.Registrar(Golpe(pieza: "Bombo"));
        int tras = paso.Progreso;

        paso.Registrar(Golpe(pieza: "Bombo"));
        Assert.AreEqual(tras, paso.Progreso,
                        "Repetir la misma pieza no es avance: si lo fuera, machacar un pad "
                        + "mantendria vivo el intento de alguien que no ha entendido nada.");

        paso.Registrar(Golpe(pieza: "Tarola"));
        Assert.Greater(paso.Progreso, tras, "Una pieza nueva si es avance.");
    }
}
