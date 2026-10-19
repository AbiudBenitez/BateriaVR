using NUnit.Framework;

/// La redaccion de los resultados. Convierte numeros en frases, que es lo unico que le dice
/// algo a alguien que nunca ha tocado.
public class TextoResultadosTests
{
    [Test]
    public void CadaUmbralDePrecisionTieneSuFrase()
    {
        Assert.AreEqual("excelente", TextoResultados.Precision(12.0));
        Assert.AreEqual("bien",      TextoResultados.Precision(31.0));
        Assert.AreEqual("regular",   TextoResultados.Precision(55.0));
        Assert.AreEqual("cuesta seguir", TextoResultados.Precision(90.0));
    }

    [Test]
    public void LosBordesCaenDelLadoBueno()
    {
        Assert.AreEqual("excelente", TextoResultados.Precision(20.0));
        Assert.AreEqual("bien",      TextoResultados.Precision(40.0));
        Assert.AreEqual("regular",   TextoResultados.Precision(70.0));
    }

    [Test]
    public void LaConstanciaUsaPalabrasDISTINTAS()
    {
        // Los dos ejes miden cosas distintas: se puede ir 30 ms atrasado todo el rato y tener
        // un pulso perfectamente estable. Si compartieran vocabulario, nadie notaria que el
        // panel esta describiendo dos veces lo mismo.
        Assert.AreEqual("muy estable", TextoResultados.Constancia(12.0));
        Assert.AreEqual("estable",     TextoResultados.Constancia(31.0));
        Assert.AreEqual("irregular",   TextoResultados.Constancia(55.0));
        Assert.AreEqual("muy irregular", TextoResultados.Constancia(90.0));

        Assert.AreNotEqual(TextoResultados.Precision(12.0), TextoResultados.Constancia(12.0));
        Assert.AreNotEqual(TextoResultados.Precision(90.0), TextoResultados.Constancia(90.0));
    }

    [Test]
    public void ElEncabezadoDiceAciertosSobreTotal()
    {
        Assert.AreEqual("Acertaste 38 de 44 notas", TextoResultados.Aciertos(38, 44));
    }

    [Test]
    public void SinNotasNoSeInventaUnPorcentaje()
    {
        Assert.AreEqual("No hubo notas que tocar", TextoResultados.Aciertos(0, 0),
                        "Dividir entre cero daria NaN y el panel mostraria basura.");
    }

    [Test]
    public void UnValorImposibleNoRevienta()
    {
        Assert.IsNotEmpty(TextoResultados.Precision(double.NaN));
        Assert.IsNotEmpty(TextoResultados.Constancia(double.NaN),
                          "Un NaN llega cuando no hubo golpes suficientes para la desviacion. "
                          + "El panel tiene que decir algo, no quedarse en blanco.");
    }
}
