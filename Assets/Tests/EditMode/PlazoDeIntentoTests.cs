using NUnit.Framework;

/// El plazo de un intento. Recibe el tiempo transcurrido en vez de leer el reloj, que es lo
/// que lo hace comprobable sin visor.
public class PlazoDeIntentoTests
{
    [Test]
    public void NoVenceAntesDeTiempo()
    {
        var plazo = new PlazoDeIntento(8f);
        plazo.Avanzar(7.9f);
        Assert.IsFalse(plazo.Vencido);
    }

    [Test]
    public void VenceAlCumplirse()
    {
        var plazo = new PlazoDeIntento(8f);
        plazo.Avanzar(8f);
        Assert.IsTrue(plazo.Vencido);
    }

    [Test]
    public void GolpearNoLoReinicia()
    {
        var plazo = new PlazoDeIntento(8f);
        for (int i = 0; i < 16; i++)
        {
            plazo.Avanzar(0.5f);
            plazo.Golpe();          // el usuario machaca pads equivocados
        }
        Assert.IsTrue(plazo.Vencido,
                      "Si golpear reiniciara el plazo, quien no ha entendido y va machacando "
                      + "no agotaria nunca los tres intentos y se quedaria atrapado, que es "
                      + "justo lo que la regla de los tres viene a impedir.");
    }

    [Test]
    public void ReiniciarLoDevuelveAlPrincipio()
    {
        var plazo = new PlazoDeIntento(8f);
        plazo.Avanzar(8f);
        plazo.Reiniciar();
        Assert.IsFalse(plazo.Vencido);
    }

    [Test]
    public void AvanzarSiLoReinicia()
    {
        var plazo = new PlazoDeIntento(8f);
        for (int i = 0; i < 16; i++)
        {
            plazo.Avanzar(0.5f);
            plazo.Avance();          // el usuario va lento pero acertando
        }
        Assert.IsFalse(plazo.Vencido,
                       "Quien va lento pero acertando no debe perder el intento a mitad: "
                       + "tocar siete piezas con calma pasa de ocho segundos con facilidad.");
    }

    [Test]
    public void GolpearSinAvanzarNoSalvaElIntento()
    {
        var plazo = new PlazoDeIntento(8f);
        for (int i = 0; i < 16; i++)
        {
            plazo.Avanzar(0.5f);
            plazo.Golpe();           // machaca el mismo pad, sin entender
        }
        Assert.IsTrue(plazo.Vencido,
                      "Es la otra mitad de la regla: si cualquier golpe salvara el intento, "
                      + "quien no ha entendido no agotaria nunca los tres y se quedaria "
                      + "atrapado.");
    }
}
