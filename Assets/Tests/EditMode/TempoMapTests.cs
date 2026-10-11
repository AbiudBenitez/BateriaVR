using NUnit.Framework;

/// La conversión entre tiempo y beats es la base del juego de ritmo: si deriva, la canción se
/// desincroniza. Se prueba sin audio porque TempoMap no depende de Unity.
public class TempoMapTests
{
    const double Tol = 1e-9;

    [Test]
    public void A120BpmUnBeatDuraMedioSegundo()
    {
        var t = new TempoConstante(120.0);
        Assert.AreEqual(0.5, t.BeatsASegundos(1.0), Tol);
        Assert.AreEqual(1.0, t.SegundosABeats(0.5), Tol);
    }

    [Test]
    public void A60BpmUnBeatDuraUnSegundo()
    {
        var t = new TempoConstante(60.0);
        Assert.AreEqual(1.0, t.BeatsASegundos(1.0), Tol);
    }

    [Test]
    public void LaIdaYVueltaDevuelveElOriginal()
    {
        var t = new TempoConstante(137.5);          // un BPM feo a propósito
        foreach (double beats in new[] { 0.0, 0.25, 1.0, 7.5, 128.0, 1000.0 })
            Assert.AreEqual(beats, t.SegundosABeats(t.BeatsASegundos(beats)), 1e-6,
                $"La ida y vuelta perdió precisión en {beats} beats.");
    }

    [Test]
    public void TiempoNegativoDaBeatsNegativos()
    {
        // Antes de que la canción empiece. Es la cuenta regresiva, no un error.
        var t = new TempoConstante(120.0);
        Assert.AreEqual(-2.0, t.SegundosABeats(-1.0), Tol);
        Assert.Less(t.BeatsASegundos(-4.0), 0.0);
    }

    [Test]
    public void UnBpmInvalidoSeRechazaAlConstruir()
    {
        Assert.Throws<System.ArgumentOutOfRangeException>(() => new TempoConstante(0.0));
        Assert.Throws<System.ArgumentOutOfRangeException>(() => new TempoConstante(-120.0));
    }

    [Test]
    public void ElBpmSeConsultaEnCualquierPunto()
    {
        var t = new TempoConstante(90.0);
        Assert.AreEqual(90.0, t.BpmEn(0.0), Tol);
        Assert.AreEqual(90.0, t.BpmEn(512.0), Tol);
    }
}
