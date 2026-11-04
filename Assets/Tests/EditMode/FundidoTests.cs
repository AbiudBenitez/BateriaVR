using NUnit.Framework;

/// El calendario de la cortinilla. Es aritmetica sobre dos duraciones: no sabe de escena.
public class FundidoTests
{
    const float F = 0.5f;    // fundido
    const float T = 1.8f;    // texto sobre negro

    static Fundido Cerrando() => new Fundido(Fundido.Sentido.Cerrando, F, T);
    static Fundido Abriendo() => new Fundido(Fundido.Sentido.Abriendo, F, T);

    [Test]
    public void ElTotalEsLaSumaDeLasDosDuraciones()
    {
        Assert.AreEqual(F + T, Cerrando().Total, 1e-4f);
        Assert.AreEqual(F + T, Abriendo().Total, 1e-4f);
    }

    [Test]
    public void CerrandoEmpiezaTransparenteYAcabaNegro()
    {
        var f = Cerrando();
        Assert.AreEqual(0f, f.Alfa(0f), 1e-4f, "La despedida arranca sobre la escena visible.");
        Assert.AreEqual(1f, f.Alfa(f.Total), 1e-4f, "Al final tiene que estar completamente negro.");
    }

    [Test]
    public void AbriendoEmpiezaNegroYAcabaTransparente()
    {
        var f = Abriendo();
        Assert.AreEqual(1f, f.Alfa(0f), 1e-4f, "La bienvenida arranca con la pantalla en negro.");
        Assert.AreEqual(0f, f.Alfa(f.Total), 1e-4f,
            "Si no acaba en cero, el jugador se queda viendo el claro a traves de un velo gris "
            + "y nada vuelve a quitarlo.");
    }

    [Test]
    public void ElAlfaNuncaSaleDeCeroUno()
    {
        foreach (var f in new[] { Cerrando(), Abriendo() })
            for (float t = -1f; t <= f.Total + 1f; t += 0.02f)
            {
                float a = f.Alfa(t);
                Assert.GreaterOrEqual(a, 0f, $"Alfa({t:F2}) = {a}");
                Assert.LessOrEqual(a, 1f, $"Alfa({t:F2}) = {a}");
            }
    }

    [Test]
    public void ElAlfaNoVaYViene()
    {
        // Un alfa que retrocede se ve como un parpadeo, y es el defecto tipico de calcular el
        // fundido con un seno o con un valor absoluto en vez de con una rampa.
        var c = Cerrando();
        float previo = c.Alfa(-1f);
        for (float t = -1f; t <= c.Total + 1f; t += 0.02f)
        {
            float a = c.Alfa(t);
            Assert.GreaterOrEqual(a, previo - 1e-4f,
                $"Cerrando, el alfa bajo de {previo} a {a} en t={t:F2}.");
            previo = a;
        }

        var ab = Abriendo();
        previo = ab.Alfa(-1f);
        for (float t = -1f; t <= ab.Total + 1f; t += 0.02f)
        {
            float a = ab.Alfa(t);
            Assert.LessOrEqual(a, previo + 1e-4f,
                $"Abriendo, el alfa subio de {previo} a {a} en t={t:F2}.");
            previo = a;
        }
    }

    [Test]
    public void ElTextoSoloSeLeeConLaPantallaCompletamenteNegra()
    {
        // EL INVARIANTE DE ESTA CLASE. El texto compite con la escena: si aparece mientras
        // todavia se ve el claro con la bateria, no se lee ninguno de los dos.
        foreach (var f in new[] { Cerrando(), Abriendo() })
            for (float t = -1f; t <= f.Total + 1f; t += 0.02f)
                if (f.TextoVisible(t))
                    Assert.AreEqual(1f, f.Alfa(t), 1e-4f,
                        $"En t={t:F2} se lee el texto con alfa {f.Alfa(t)}: la escena todavia "
                        + "se ve detras.");
    }

    [Test]
    public void EnLaDespedidaElTextoEntraDespuesDelFundido()
    {
        var f = Cerrando();
        Assert.IsFalse(f.TextoVisible(F * 0.5f),
            "A mitad del fundido la pantalla no esta negra todavia.");
        Assert.IsTrue(f.TextoVisible(F + T * 0.5f),
            "Con la pantalla ya negra, la despedida tiene que leerse.");
    }

    [Test]
    public void EnLaBienvenidaElTextoSeLeeAntesDeQueAparezcaLaEscena()
    {
        var f = Abriendo();
        Assert.IsTrue(f.TextoVisible(T * 0.5f),
            "El nombre se lee sobre el negro inicial, que es para lo que ese negro existe.");
        Assert.IsFalse(f.TextoVisible(T + F * 0.5f),
            "Cuando el fundido ya empezo a abrir, el nombre estorba.");
    }

    [Test]
    public void TerminaSoloAlFinal()
    {
        var f = Cerrando();
        Assert.IsFalse(f.Termino(0f));
        Assert.IsFalse(f.Termino(f.Total - 0.05f),
            "Terminar antes de tiempo en la despedida cierra la aplicacion a media frase.");
        Assert.IsTrue(f.Termino(f.Total));
        Assert.IsTrue(f.Termino(f.Total + 10f));
    }

    [Test]
    public void UnFundidoDeCeroSegundosNoDivideEntreCero()
    {
        // Un corte seco es una configuracion legitima, y es justo la que rompe una rampa
        // escrita como t / segundosDeFundido.
        var f = new Fundido(Fundido.Sentido.Cerrando, 0f, T);
        Assert.AreEqual(1f, f.Alfa(0f), 1e-4f, "Sin fundido, el negro entra de golpe.");
        Assert.IsTrue(f.TextoVisible(0f));
        Assert.AreEqual(T, f.Total, 1e-4f);
        for (float t = -1f; t <= f.Total + 1f; t += 0.05f)
        {
            float a = f.Alfa(t);
            Assert.IsFalse(float.IsNaN(a) || float.IsInfinity(a), $"Alfa({t:F2}) = {a}");
        }
    }

    [Test]
    public void AbriendoConFundidoDeCeroAcabaTransparenteYNoNegro()
    {
        // LA LAGUNA QUE DEJABA LA PRUEBA DE ARRIBA: solo cubria Cerrando. En Abriendo, un corte
        // seco es el caso donde el orden de las comprobaciones decide el resultado: si se mira
        // "u <= 0" antes que "u >= fundido", con los dos a cero gana el primero y la cortinilla
        // se queda NEGRA para siempre con la escena detras. No hay division entre cero que
        // delate el error: devuelve 1 tranquilamente.
        var f = new Fundido(Fundido.Sentido.Abriendo, 0f, T);
        Assert.AreEqual(T, f.Total, 1e-4f);
        Assert.AreEqual(1f, f.Alfa(0f), 1e-4f, "Arranca en negro, que es para lo que existe.");
        Assert.AreEqual(0f, f.Alfa(f.Total), 1e-4f,
            "Sin fundido la escena aparece de golpe, pero APARECE.");
        Assert.IsTrue(f.Termino(f.Total));
    }

    [Test]
    public void UnTextoDeCeroSegundosSigueSiendoValido()
    {
        // La bienvenida podria no querer texto. No tiene que reventar ni dejar el alfa colgado.
        var f = new Fundido(Fundido.Sentido.Abriendo, F, 0f);
        Assert.AreEqual(F, f.Total, 1e-4f);
        Assert.AreEqual(0f, f.Alfa(f.Total), 1e-4f);
    }
}
