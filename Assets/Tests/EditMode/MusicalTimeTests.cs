using NUnit.Framework;

/// Descomposición de una posición en beats. Es lo que permite colocar notas en un beatmap
/// hablando de compases en lugar de números sueltos.
public class MusicalTimeTests
{
    const double Tol = 1e-9;

    [Test]
    public void ElPrimerBeatEsCompasCeroPulsoCero()
    {
        var p = MusicalTime.Descomponer(0.0, pulsosPorCompas: 4);
        Assert.AreEqual(0, p.Compas);
        Assert.AreEqual(0, p.Pulso);
        Assert.AreEqual(0.0, p.Subdivision, Tol);
    }

    [Test]
    public void ElBeatCuatroAbreElSegundoCompas()
    {
        var p = MusicalTime.Descomponer(4.0, pulsosPorCompas: 4);
        Assert.AreEqual(1, p.Compas);
        Assert.AreEqual(0, p.Pulso);
    }

    [Test]
    public void LaSubdivisionEsLaFraccionDelPulso()
    {
        // Beat 6.5 en 4/4: segundo compás, tercer pulso, a mitad de camino del siguiente.
        var p = MusicalTime.Descomponer(6.5, pulsosPorCompas: 4);
        Assert.AreEqual(1, p.Compas);
        Assert.AreEqual(2, p.Pulso);
        Assert.AreEqual(0.5, p.Subdivision, Tol);
    }

    [Test]
    public void FuncionaEnCompasDeTres()
    {
        var p = MusicalTime.Descomponer(7.0, pulsosPorCompas: 3);
        Assert.AreEqual(2, p.Compas);     // 7 = 2 compases de 3 + 1
        Assert.AreEqual(1, p.Pulso);
    }

    [Test]
    public void UnBeatNegativoDaCompasNegativo()
    {
        // Cuenta regresiva: un pulso antes de que la canción empiece.
        var p = MusicalTime.Descomponer(-1.0, pulsosPorCompas: 4);
        Assert.AreEqual(-1, p.Compas);
        Assert.AreEqual(3, p.Pulso);
        Assert.AreEqual(0.0, p.Subdivision, Tol);
    }

    [Test]
    public void ElPulsoNuncaSeSaleDelCompas()
    {
        for (double b = -8.0; b <= 8.0; b += 0.125)
        {
            var p = MusicalTime.Descomponer(b, pulsosPorCompas: 4);
            Assert.That(p.Pulso, Is.InRange(0, 3), $"Pulso fuera de rango en beat {b}.");
            Assert.That(p.Subdivision, Is.InRange(0.0, 1.0), $"Subdivisión fuera en beat {b}.");
        }
    }

    [Test]
    public void UnCompasInvalidoSeRechaza()
    {
        Assert.Throws<System.ArgumentOutOfRangeException>(
            () => MusicalTime.Descomponer(4.0, pulsosPorCompas: 0));
    }

    [Test]
    public void SeRecomponeElBeatDesdeLaDescomposicion()
    {
        foreach (double beat in new[] { 0.0, 3.25, 6.5, 15.75, -2.5 })
        {
            var p = MusicalTime.Descomponer(beat, pulsosPorCompas: 4);
            Assert.AreEqual(beat, p.ABeat(pulsosPorCompas: 4), 1e-9,
                $"La recomposición no devolvió el beat original en {beat}.");
        }
    }
}
