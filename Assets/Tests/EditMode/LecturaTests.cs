using NUnit.Framework;

/// Cuanto se sostiene una frase. Una funcion sobre una cadena: no sabe de escena.
public class LecturaTests
{
    [Test]
    public void CuentaLasPalabras()
    {
        Assert.AreEqual(4, Lectura.Palabras("Mira y repite ahora"));
        Assert.AreEqual(1, Lectura.Palabras("Hola"));
    }

    [Test]
    public void LosEspaciosDeMasNoCuentanComoPalabras()
    {
        Assert.AreEqual(2, Lectura.Palabras("   suave    fuerte   "),
            "Una cadena partida por ' ' a secas devuelve entradas vacias y las cuenta.");
    }

    [Test]
    public void ElSaltoDeLineaSeparaPalabras()
    {
        // EL CASO NORMAL, NO EL RARO: el rotulo compone "$"{n} de 4\n{frase}"", asi que casi
        // toda frase que pasa por aqui lleva un salto.
        Assert.AreEqual(6, Lectura.Palabras("2 de 4\nSigue el ritmo"));
        Assert.AreEqual(3, Lectura.Palabras("uno\ndos\ttres"));
    }

    [Test]
    public void LaPuntuacionNoInventaPalabras()
    {
        Assert.AreEqual(4, Lectura.Palabras("Bien hecho. Bueno, comencemos."));
        Assert.AreEqual(3, Lectura.Palabras("Hola, ¿que tal?"));
    }

    [Test]
    public void NullYVacioDevuelvenElMinimo()
    {
        Assert.AreEqual(0, Lectura.Palabras(null));
        Assert.AreEqual(0, Lectura.Palabras(""));
        Assert.AreEqual(0, Lectura.Palabras("   \n  "));
        Assert.AreEqual(Lectura.MinimoSegundos, Lectura.Segundos(null), 1e-4f);
        Assert.AreEqual(Lectura.MinimoSegundos, Lectura.Segundos(""), 1e-4f);
    }

    [Test]
    public void NuncaBajaDelMinimo()
    {
        // Tres palabras son 1.05 s, por debajo del minimo. Es la consigna de casi todos los
        // pasos, asi que este caso es la mayoria y no el borde.
        Assert.AreEqual(Lectura.MinimoSegundos, Lectura.Segundos("Toca la pieza"), 1e-4f);
        Assert.AreEqual(Lectura.MinimoSegundos, Lectura.Segundos("Sigue el ritmo"), 1e-4f);
    }

    [Test]
    public void UnaFraseLargaPasaDeCuatroSegundos()
    {
        // La presentacion del paso 4, que es la mas larga del tutorial: trece palabras.
        //
        // Decian doce, y las conte a mano mal: son trece. La implementacion estaba bien y esta
        // prueba era la equivocada, que es justo el caso en el que NO se toca la asercion para
        // que pase. Lo que se corrige es el dato -el conteo-, no lo que la prueba afirma: que
        // una frase asi pasa de cuatro segundos.
        const string frase = "Puedes golpear con tres fuerzas distintas: suave, medio y fuerte. "
                           + "Prueba cada una.";
        Assert.AreEqual(13, Lectura.Palabras(frase));
        Assert.Greater(Lectura.Segundos(frase), 4f,
            "En menos de cuatro segundos no se lee, y el plazo del intento arranca despues.");
        Assert.AreEqual(13 * Lectura.SegundosPorPalabra, Lectura.Segundos(frase), 1e-4f);
    }

    [Test]
    public void CreceConLasPalabras()
    {
        float previo = 0f;
        string frase = "";
        for (int i = 0; i < 20; i++)
        {
            frase += "palabra ";
            float s = Lectura.Segundos(frase);
            Assert.GreaterOrEqual(s, previo, $"Con {i + 1} palabras bajo de {previo} a {s}.");
            previo = s;
        }
        Assert.Greater(previo, Lectura.MinimoSegundos,
            "Veinte palabras tienen que pasar del minimo, o la funcion devuelve una constante.");
    }
}
