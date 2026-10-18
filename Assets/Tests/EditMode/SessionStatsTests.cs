using NUnit.Framework;

/// Las métricas de sesión son aritmética sobre dos listas de números. No saben de audio, de
/// escena ni de reloj, y por eso se prueban sin nada de eso.
public class SessionStatsTests
{
    const double Tol = 1e-6;

    [Test]
    public void CalculaMediaMedianaYExtremos()
    {
        // Cinco desfases conocidos: media 6, mediana 4, min -2, max 20.
        var d = new[] { 5.0, -2.0, 20.0, 3.0, 4.0 };
        var r = SessionStats.Calcular(d, d.Length);

        Assert.AreEqual(5, r.n);
        Assert.AreEqual(6.0, r.mediaMs, Tol);
        Assert.AreEqual(4.0, r.medianaMs, Tol);
        Assert.AreEqual(-2.0, r.minMs, Tol);
        Assert.AreEqual(20.0, r.maxMs, Tol);
    }

    [Test]
    public void LaMedianaDeUnNumeroParDeValoresPromedia()
    {
        var d = new[] { 10.0, 20.0, 30.0, 40.0 };
        Assert.AreEqual(25.0, SessionStats.Calcular(d, d.Length).medianaMs, Tol);
    }

    [Test]
    public void ValoresIdenticosDanDesviacionCero()
    {
        // Es el caso perfecto, no un error: tocar siempre con el mismo desfase.
        var d = new[] { 7.0, 7.0, 7.0, 7.0 };
        var r = SessionStats.Calcular(d, d.Length);

        Assert.AreEqual(0.0, r.desviacionMs, Tol);
        Assert.AreEqual(7.0, r.mediaMs, Tol);
    }

    [Test]
    public void UnaListaVaciaDevuelveCerosYNoRevienta()
    {
        // Una sesión sin golpes es un caso real: el usuario se pone el visor y se lo quita.
        var r = SessionStats.Calcular(new double[0], 0);

        Assert.AreEqual(0, r.n);
        Assert.AreEqual(0.0, r.mediaMs, Tol);
        Assert.AreEqual(0.0, r.desviacionMs, Tol);
    }

    [Test]
    public void SoloSeUsanLosPrimerosNElementos()
    {
        // El arreglo se reserva entero en Awake pero solo se llena en parte: el resto son
        // ceros que NO deben entrar en la estadística.
        var d = new double[100];
        d[0] = 10.0; d[1] = 20.0; d[2] = 30.0;

        var r = SessionStats.Calcular(d, 3);
        Assert.AreEqual(3, r.n);
        Assert.AreEqual(20.0, r.mediaMs, Tol);
    }

    [Test]
    public void ElPercentil90DejaElDiezPorCientoPeorFuera()
    {
        var d = new double[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 100 };
        var r = SessionStats.Calcular(d, d.Length);

        // El p90 por interpolación sobre diez valores cae entre el 9 y el 100.
        Assert.Greater(r.p90Ms, 9.0);
        Assert.Less(r.p90Ms, 100.0);
    }

    [Test]
    public void UnSoloGolpeNoProduceConstanciaDePulso()
    {
        // La constancia se mide sobre intervalos, y un intervalo necesita dos golpes.
        var t = new[] { 1.0 };
        Assert.AreEqual(0.0, SessionStats.ConstanciaPulsoMs(t, 1), Tol);
        Assert.AreEqual(0.0, SessionStats.ConstanciaPulsoMs(new double[0], 0), Tol);
    }

    [Test]
    public void LaConstanciaDePulsoIgnoraElDesfaseConstante()
    {
        // ESTA es la prueba que separa las dos métricas del diseño.
        //
        // Golpes cada 0.5 s exactos, pero todos 30 ms tarde respecto de la rejilla. Contra la
        // rejilla la desviación es alta; el pulso propio es perfecto. Si alguien implementara
        // las dos métricas igual, esta prueba lo detecta.
        var instantes = new[] { 10.03, 10.53, 11.03, 11.53, 12.03 };
        Assert.AreEqual(0.0, SessionStats.ConstanciaPulsoMs(instantes, instantes.Length), 1e-3,
            "Un pulso perfectamente regular debe dar constancia cero, por muy atrasado que vaya.");

        var desfases = new[] { 30.0, 30.0, 30.0, 30.0, 30.0 };
        Assert.AreEqual(30.0, SessionStats.Calcular(desfases, desfases.Length).mediaMs, Tol,
            "La media contra la rejilla sí debe recoger el atraso constante.");
    }

    [Test]
    public void UnPulsoIrregularDaConstanciaAlta()
    {
        // Intervalos de 0.4, 0.6, 0.4 y 0.6 segundos: media 0.5 con desviación de 100 ms.
        var instantes = new[] { 0.0, 0.4, 1.0, 1.4, 2.0 };
        double c = SessionStats.ConstanciaPulsoMs(instantes, instantes.Length);

        Assert.AreEqual(100.0, c, 1.0,
            "Intervalos alternando 400 y 600 ms deben dar unos 100 ms de desviación.");
    }
}
