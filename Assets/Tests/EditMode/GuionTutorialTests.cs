using NUnit.Framework;

/// El guion conduce la secuencia y cuenta los intentos. No sabe de pads ni de audio: recibe
/// golpes ya traducidos y avisos de que venció el plazo.
public class GuionTutorialTests
{
    /// Paso de mentira, para probar el guion sin arrastrar las reglas de los pasos reales.
    sealed class PasoFalso : PasoTutorial
    {
        readonly string id;
        public PasoFalso(string id) { this.id = id; }
        public bool Listo;
        public override string Id => id;
        public override bool Completo => Listo;
        public override void Registrar(in GolpeTutorial golpe) { }
        public override void Reiniciar() { Listo = false; }
    }

    static GolpeTutorial Golpe()
        => new GolpeTutorial("Bombo", HitIntensity.Medio, HitJudge.Veredicto.Perfect);

    [Test]
    public void ArrancaEnElPrimerPaso()
    {
        var a = new PasoFalso("A");
        var guion = new GuionTutorial(new PasoTutorial[] { a, new PasoFalso("B") });
        Assert.AreSame(a, guion.PasoActual);
        Assert.IsFalse(guion.Terminado);
    }

    [Test]
    public void AlCompletarseUnPasoAvanzaAlSiguiente()
    {
        var a = new PasoFalso("A");
        var b = new PasoFalso("B");
        var guion = new GuionTutorial(new PasoTutorial[] { a, b });
        a.Listo = true;
        guion.Registrar(Golpe());
        Assert.AreSame(b, guion.PasoActual);
    }

    [Test]
    public void AlCompletarseElUltimoPasoTermina()
    {
        var a = new PasoFalso("A");
        var guion = new GuionTutorial(new PasoTutorial[] { a });
        a.Listo = true;
        guion.Registrar(Golpe());
        Assert.IsTrue(guion.Terminado);
    }

    [Test]
    public void TresPlazosVencidosAvanzanIgual()
    {
        var a = new PasoFalso("A");
        var b = new PasoFalso("B");
        var guion = new GuionTutorial(new PasoTutorial[] { a, b });
        guion.VencioElPlazo();
        Assert.AreSame(a, guion.PasoActual, "Al primer fallo se vuelve a demostrar.");
        guion.VencioElPlazo();
        Assert.AreSame(a, guion.PasoActual);
        guion.VencioElPlazo();
        Assert.AreSame(b, guion.PasoActual,
                       "Al tercero avanza igual: un tutorial que bloquea convierte una prueba "
                       + "con usuarios en una sesion de frustracion.");
    }

    [Test]
    public void GolpearMalNoConsumeIntentos()
    {
        var guion = new GuionTutorial(new PasoTutorial[] { new PasoFalso("A") });
        for (int i = 0; i < 50; i++) guion.Registrar(Golpe());
        Assert.AreEqual(1, guion.IntentoActual,
                        "Solo el reloj gasta intentos. Probar cosas es como se aprende en "
                        + "realidad virtual, y penalizar la exploracion ensena a no explorar.");
    }

    [Test]
    public void CadaIntentoReiniciaElPaso()
    {
        var a = new PasoFalso("A");
        var guion = new GuionTutorial(new PasoTutorial[] { a, new PasoFalso("B") });
        a.Listo = true;
        guion.VencioElPlazo();
        Assert.IsFalse(a.Listo, "Sin reiniciar, el progreso a medias del intento anterior "
                                + "contaria para el siguiente.");
    }

    [Test]
    public void ElResultadoRegistraIntentosYSiSeLogro()
    {
        var a = new PasoFalso("A");
        var b = new PasoFalso("B");
        var guion = new GuionTutorial(new PasoTutorial[] { a, b });

        guion.VencioElPlazo();          // intento 1 de A falla
        a.Listo = true;
        guion.Registrar(Golpe());       // A se logra en el intento 2

        guion.VencioElPlazo();
        guion.VencioElPlazo();
        guion.VencioElPlazo();          // B agota los tres

        var r = guion.Resultados;
        Assert.AreEqual(2, r.Length);
        Assert.AreEqual("A", r[0].Id);
        Assert.AreEqual(2, r[0].Intentos);
        Assert.IsTrue(r[0].Logrado);
        Assert.AreEqual("B", r[1].Id);
        Assert.AreEqual(3, r[1].Intentos);
        Assert.IsFalse(r[1].Logrado);
    }

    [Test]
    public void UnGuionVacioEstaTerminadoDesdeElPrincipio()
    {
        var guion = new GuionTutorial(new PasoTutorial[0]);
        Assert.IsTrue(guion.Terminado);
        Assert.IsNull(guion.PasoActual);
    }

    [Test]
    public void ElRegistroLlevaCadaPasoConSusIntentos()
    {
        var resultados = new[]
        {
            new GuionTutorial.Resultado { Id = "IT.1a", Intentos = 1, Logrado = true },
            new GuionTutorial.Resultado { Id = "IT.3",  Intentos = 3, Logrado = false },
        };
        var v = RegistroTutorial.Construir(resultados, new[] { 6.4f, 37.9f }, completado: true);

        Assert.AreEqual(2, v.pasos.Length);
        Assert.AreEqual("IT.1a", v.pasos[0].id);
        Assert.AreEqual(1, v.pasos[0].intentos);
        Assert.AreEqual(6.4f, v.pasos[0].segundos, 0.001f);
        Assert.IsFalse(v.pasos[1].logrado);
        Assert.AreEqual(44.3f, v.segundosTotales, 0.001f,
                        "El total tiene que salir de la suma, no de un reloj aparte que "
                        + "podria discrepar de los tramos.");
    }

    [Test]
    public void ElRegistroToleraQueFaltenTiempos()
    {
        var resultados = new[]
        {
            new GuionTutorial.Resultado { Id = "IT.1a", Intentos = 1, Logrado = true },
        };
        var v = RegistroTutorial.Construir(resultados, new float[0], completado: false);
        Assert.AreEqual(1, v.pasos.Length);
        Assert.AreEqual(0f, v.pasos[0].segundos, 0.001f,
                        "Un tiempo que falta vale cero, no revienta: el registro no puede "
                        + "perderse entero porque falte un dato secundario.");
    }
}
