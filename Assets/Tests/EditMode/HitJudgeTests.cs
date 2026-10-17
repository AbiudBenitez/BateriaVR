using NUnit.Framework;

/// El juez convierte un desfase en un veredicto. Es aritmética pura sobre un número: no sabe
/// de tempo, ni de audio, ni de escena, y por eso se prueba sin nada de eso.
public class HitJudgeTests
{
    [Test]
    public void EnElInstanteExactoEsPerfect()
    {
        Assert.AreEqual(HitJudge.Veredicto.Perfect, HitJudge.Juzgar(0.0, 25.0, 60.0));
    }

    [Test]
    public void DentroDeLaVentanaEstrechaEsPerfect()
    {
        Assert.AreEqual(HitJudge.Veredicto.Perfect, HitJudge.Juzgar(24.0, 25.0, 60.0));
    }

    [Test]
    public void FueraDeLaEstrechaPeroDentroDeLaAnchaEsGood()
    {
        Assert.AreEqual(HitJudge.Veredicto.Good, HitJudge.Juzgar(26.0, 25.0, 60.0));
    }

    [Test]
    public void FueraDeLaAnchaEsMiss()
    {
        Assert.AreEqual(HitJudge.Veredicto.Miss, HitJudge.Juzgar(61.0, 25.0, 60.0));
    }

    [Test]
    public void AdelantarseValeLoMismoQueAtrasarse()
    {
        // La simetría importa: un golpe 24 ms antes del beat está tan bien ejecutado como uno
        // 24 ms después. Penalizar un lado sería arbitrario.
        Assert.AreEqual(HitJudge.Juzgar(24.0, 25.0, 60.0), HitJudge.Juzgar(-24.0, 25.0, 60.0));
        Assert.AreEqual(HitJudge.Juzgar(40.0, 25.0, 60.0), HitJudge.Juzgar(-40.0, 25.0, 60.0));
        Assert.AreEqual(HitJudge.Juzgar(70.0, 25.0, 60.0), HitJudge.Juzgar(-70.0, 25.0, 60.0));
    }

    [Test]
    public void LasFronterasExactasCaenDelLadoGeneroso()
    {
        // Justo en 25.0 cuenta como Perfect, y justo en 60.0 como Good. Un jugador que clava
        // la frontera no debe ser castigado por un redondeo.
        Assert.AreEqual(HitJudge.Veredicto.Perfect, HitJudge.Juzgar(25.0, 25.0, 60.0));
        Assert.AreEqual(HitJudge.Veredicto.Good,    HitJudge.Juzgar(60.0, 25.0, 60.0));
    }

    [Test]
    public void UmbralesCruzadosNoInviertenLaEscala()
    {
        // Mismo criterio que HitIntensity: un error en el inspector no debe invertir el
        // significado de los veredictos.
        Assert.AreEqual(HitJudge.Veredicto.Perfect, HitJudge.Juzgar(10.0, 60.0, 25.0));
        Assert.AreEqual(HitJudge.Veredicto.Miss,    HitJudge.Juzgar(90.0, 60.0, 25.0));
    }
}
