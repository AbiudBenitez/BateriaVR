using NUnit.Framework;

/// El eco juzga un golpe contra los instantes en que se le esperaba. Es aritmetica sobre
/// numeros: no sabe de audio ni de escena.
public class EcoRitmicoTests
{
    static EcoRitmico Eco() => new EcoRitmico(new[] { 10.0, 11.0, 12.0, 13.0 },
                                              ventanaPerfectMs: 25.0, ventanaGoodMs: 60.0);

    [Test]
    public void EnElInstanteExactoEsPerfect()
    {
        Assert.AreEqual(HitJudge.Veredicto.Perfect, Eco().Juzgar(11.0));
    }

    [Test]
    public void ElegirElInstanteMasCercanoYNoElPrimero()
    {
        // 12.010 esta a 10 ms del tercer golpe y a mas de un segundo del primero.
        Assert.AreEqual(HitJudge.Veredicto.Perfect, Eco().Juzgar(12.010),
                        "Juzgar siempre contra el primero daria Miss a un golpe perfecto.");
    }

    [Test]
    public void FueraDeLaVentanaAnchaEsMiss()
    {
        Assert.AreEqual(HitJudge.Veredicto.Miss, Eco().Juzgar(11.500));
    }

    [Test]
    public void AdelantarseTambienCuenta()
    {
        Assert.AreEqual(HitJudge.Veredicto.Good, Eco().Juzgar(10.960),
                        "Los jugadores se adelantan sistematicamente. Una ventana que solo "
                        + "perdonara el retraso castigaria el error humano mas comun.");
    }

    [Test]
    public void CadaInstanteSeConsumeUnaSolaVez()
    {
        var eco = Eco();
        Assert.AreEqual(HitJudge.Veredicto.Perfect, eco.Juzgar(11.0));
        Assert.AreEqual(HitJudge.Veredicto.Miss, eco.Juzgar(11.0),
                        "Sin consumir, golpear cuatro veces seguidas sobre una sola nota "
                        + "aprobaria el paso entero.");
    }

    [Test]
    public void SinInstantesTodoEsMiss()
    {
        var eco = new EcoRitmico(new double[0], 25.0, 60.0);
        Assert.AreEqual(HitJudge.Veredicto.Miss, eco.Juzgar(11.0));
    }

    [Test]
    public void DevuelveElDesfaseConSuSigno()
    {
        // Esperados en 11.0 y 12.0 (ver Eco()). Negativo es adelantado, y es el signo que
        // importa: si la media de la poblacion sale en -60 ms el problema no es el usuario,
        // es la rejilla contra la que se le mide.
        Eco().Juzgar(10.980, out double adelantado);
        Assert.AreEqual(-20.0, adelantado, 0.001);

        Eco().Juzgar(11.020, out double atrasado);
        Assert.AreEqual(20.0, atrasado, 0.001);
    }

    [Test]
    public void ElDesfaseExisteTambienEnLosMiss()
    {
        // Es el caso que mas importa registrar: un Miss por 80 ms y un Miss por 400 son
        // diagnosticos opuestos, y sin el desfase los dos se guardan igual.
        var v = Eco().Juzgar(11.500, out double desfase);
        Assert.AreEqual(HitJudge.Veredicto.Miss, v);
        Assert.AreEqual(500.0, desfase, 0.001);
    }
}
