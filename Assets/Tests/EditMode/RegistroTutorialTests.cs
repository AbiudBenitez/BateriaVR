using NUnit.Framework;

public class RegistroTutorialTests
{
    static GuionTutorial.Resultado[] DosPasos() => new[]
    {
        new GuionTutorial.Resultado { Id = "IT.1", Intentos = 1, Logrado = true },
        new GuionTutorial.Resultado { Id = "IT.2", Intentos = 3, Logrado = false },
    };

    [Test]
    public void SinGolpesElTiempoAlPrimeroEsNegativo()
    {
        // Cero seria indistinguible de golpear en el instante exacto, que es un dato real y
        // distinto. Negativo solo puede significar que no hubo golpe.
        var v = RegistroTutorial.Construir(DosPasos(), new[] { 4f, 9f }, completado: false);
        Assert.AreEqual(-1f, v.pasos[0].segundosHastaPrimerGolpe);
        Assert.AreEqual(-1f, v.pasos[1].segundosHastaPrimerGolpe);
    }

    [Test]
    public void GuardaElTiempoAlPrimerGolpeDeCadaPaso()
    {
        var v = RegistroTutorial.Construir(DosPasos(), new[] { 4f, 9f }, completado: true,
                                           segundosHastaPrimerGolpe: new[] { 0.8f, 5.2f });
        Assert.AreEqual(0.8f, v.pasos[0].segundosHastaPrimerGolpe, 0.001f);
        Assert.AreEqual(5.2f, v.pasos[1].segundosHastaPrimerGolpe, 0.001f);
    }

    [Test]
    public void GuardaLosGolpesCrudos()
    {
        // El archivo lleva los datos crudos, igual que SessionStats: un informe que solo lleva
        // promedios no se puede reanalizar, y el informe final va a necesitar graficas.
        var golpes = new[]
        {
            new RegistroTutorial.GolpeVolcado
            {
                paso = "IT.2", intento = 1, pieza = "Bombo",
                veredicto = "Good", desfaseMs = -58.3f, segundoDelPaso = 1.4f,
            },
        };
        var v = RegistroTutorial.Construir(DosPasos(), new[] { 4f, 9f }, completado: true,
                                           golpes: golpes);

        Assert.AreEqual(1, v.golpes.Length);
        Assert.AreEqual(-58.3f, v.golpes[0].desfaseMs, 0.001f,
            "El desfase con su signo es el dato que distingue 'no entendio' de 'fallo por 58 ms'.");
        Assert.AreEqual("Bombo", v.golpes[0].pieza);
    }

    [Test]
    public void SinGolpesElArregloVaVacioYNoNulo()
    {
        // Un null en el JSON obliga a cada lector a comprobarlo. Un arreglo vacio no.
        var v = RegistroTutorial.Construir(DosPasos(), new[] { 4f, 9f }, completado: false);
        Assert.IsNotNull(v.golpes);
        Assert.AreEqual(0, v.golpes.Length);
    }

    [Test]
    public void UnTiempoQueFaltaNoRevientaElVolcadoEntero()
    {
        // El registro no puede perderse entero porque falte un dato secundario: es la evidencia
        // de la medida 6 y se escribe una sola vez, al salir.
        var v = RegistroTutorial.Construir(DosPasos(), new[] { 4f }, completado: false,
                                           segundosHastaPrimerGolpe: new[] { 0.5f });
        Assert.AreEqual(2, v.pasos.Length);
        Assert.AreEqual(0f, v.pasos[1].segundos);
        Assert.AreEqual(-1f, v.pasos[1].segundosHastaPrimerGolpe);
    }
}
