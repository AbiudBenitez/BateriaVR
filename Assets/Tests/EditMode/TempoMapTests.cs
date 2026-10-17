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

    /// Tempo que cambia a mitad de pieza. No es una implementación de producción: existe solo
    /// para comprobar que quien consuma ITempoMap no pueda asumir un tempo fijo.
    sealed class TempoDeDosTramos : ITempoMap
    {
        readonly double bpmA, bpmB, beatDelCambio;

        public TempoDeDosTramos(double bpmA, double bpmB, double beatDelCambio)
        {
            this.bpmA = bpmA; this.bpmB = bpmB; this.beatDelCambio = beatDelCambio;
        }

        public double BeatsASegundos(double beats)
        {
            if (beats <= beatDelCambio) return beats * 60.0 / bpmA;
            double hastaElCambio = beatDelCambio * 60.0 / bpmA;
            return hastaElCambio + (beats - beatDelCambio) * 60.0 / bpmB;
        }

        public double SegundosABeats(double segundos)
        {
            double segundosDelCambio = beatDelCambio * 60.0 / bpmA;
            if (segundos <= segundosDelCambio) return segundos * bpmA / 60.0;
            return beatDelCambio + (segundos - segundosDelCambio) * bpmB / 60.0;
        }

        public double BpmEn(double beats) => beats <= beatDelCambio ? bpmA : bpmB;
    }

    [Test]
    public void LaIdaYVueltaSeMantieneConTempoVariable()
    {
        // 90 BPM los primeros 16 beats, 60 BPM después: el descenso del iso-principio.
        ITempoMap t = new TempoDeDosTramos(90.0, 60.0, 16.0);

        foreach (double beats in new[] { 0.0, 8.0, 16.0, 24.0, 64.0 })
            Assert.AreEqual(beats, t.SegundosABeats(t.BeatsASegundos(beats)), 1e-6,
                $"La ida y vuelta falló en {beats} beats con tempo variable.");
    }

    [Test]
    public void ElTempoVariableCambiaElBpmSegunElPunto()
    {
        ITempoMap t = new TempoDeDosTramos(90.0, 60.0, 16.0);
        Assert.AreEqual(90.0, t.BpmEn(4.0), Tol);
        Assert.AreEqual(60.0, t.BpmEn(32.0), Tol);
    }
}
