using NUnit.Framework;
using UnityEngine;

/// Comprueba el cursor del aro: a qué nota mira cada pad y cuándo deja de mirarla.
///
/// Es la parte del componente que puede equivocarse en silencio. El dibujo se ve o no se ve en
/// el visor; el cursor, si avanza una nota antes de tiempo, apaga el aro justo en el golpe y no
/// deja rastro de por qué.
public class AroDeNotaTests
{
    DrumKitPiece bombo, tarola;

    [SetUp]
    public void Preparar()
    {
        bombo = ScriptableObject.CreateInstance<DrumKitPiece>();
        bombo.nombrePieza = "Bombo";
        tarola = ScriptableObject.CreateInstance<DrumKitPiece>();
        tarola.nombrePieza = "Tarola";
    }

    [TearDown]
    public void Limpiar()
    {
        Object.DestroyImmediate(bombo);
        Object.DestroyImmediate(tarola);
    }

    static NoteMatcher.Pendiente Nota(double tiempo, DrumKitPiece pieza, bool juzgada = false)
        => new NoteMatcher.Pendiente { tiempo = tiempo, pieza = pieza, juzgada = juzgada };

    [Test]
    public void DevuelveLaProximaNotaDeSuPieza()
    {
        var pend = new[] { Nota(10.0, bombo), Nota(11.0, tarola) };
        int cursor = 0;

        Assert.AreEqual(10.0, AroDeNota.ProximaNota(bombo, ref cursor, pend, 9.5, 1.5f), 1e-9);
    }

    [Test]
    public void IgnoraLasNotasDeOtraPieza()
    {
        // El defecto que esto impide: un aro que cuenta la nota del vecino se cierra cuando no
        // toca, y el jugador golpea su pad en el momento de otro.
        var pend = new[] { Nota(10.0, tarola), Nota(10.5, tarola), Nota(11.0, bombo) };
        int cursor = 0;

        Assert.AreEqual(11.0, AroDeNota.ProximaNota(bombo, ref cursor, pend, 10.0, 1.5f), 1e-9);
    }

    [Test]
    public void NoSeEnciendeAntesDeLaCuentaAtras()
    {
        // A 5 s de la nota con una cuenta de 1.5 el aro no existe todavía. Si se encendiera,
        // los siete aros estarían dibujados todo el rato y ninguno significaría nada.
        var pend = new[] { Nota(10.0, bombo) };
        int cursor = 0;

        Assert.Less(AroDeNota.ProximaNota(bombo, ref cursor, pend, 5.0, 1.5f), 0.0);
    }

    [Test]
    public void SeEnciendeJustoAlEntrarEnLaCuenta()
    {
        var pend = new[] { Nota(10.0, bombo) };
        int cursor = 0;

        Assert.AreEqual(10.0, AroDeNota.ProximaNota(bombo, ref cursor, pend, 8.5, 1.5f), 1e-9);
    }

    [Test]
    public void SigueMirandoLaNotaDentroDeLaVentanaDeMiss()
    {
        // 30 ms después del instante la nota aún se puede acertar: la ventana de Good es 60.
        // Si el cursor avanzara aquí, el aro se apagaría en el golpe y volvería con el color
        // del veredicto hasta cuatro fotogramas después.
        var pend = new[] { Nota(10.0, bombo) };
        int cursor = 0;

        Assert.AreEqual(10.0, AroDeNota.ProximaNota(bombo, ref cursor, pend, 10.030, 1.5f), 1e-9);
        Assert.AreEqual(0, cursor, "El cursor no debe avanzar mientras la nota siga viva.");
    }

    [Test]
    public void SueltaLaNotaAlExpirarLaVentana()
    {
        var pend = new[] { Nota(10.0, bombo), Nota(12.0, bombo) };
        int cursor = 0;

        // 100 ms después ya es Miss resuelto: el aro pasa a la siguiente, que todavía no entra.
        Assert.Less(AroDeNota.ProximaNota(bombo, ref cursor, pend, 10.100, 1.5f), 0.0);
        Assert.AreEqual(1, cursor);
    }

    [Test]
    public void SaltaLaNotaYaJuzgada()
    {
        var pend = new[] { Nota(10.0, bombo, juzgada: true), Nota(10.4, bombo) };
        int cursor = 0;

        Assert.AreEqual(10.4, AroDeNota.ProximaNota(bombo, ref cursor, pend, 9.9, 1.5f), 1e-9);
        Assert.AreEqual(1, cursor);
    }

    [Test]
    public void AcumulaLasNotasSeguidasDeLaMismaPieza()
    {
        // EL DEFECTO QUE ESTO ARREGLA, reportado desde el visor: con un solo aro por pad, la
        // segunda de dos notas seguidas no se veia y habia que adivinarla de memoria.
        //
        // El bombo de 04_Rock_120 dobla a 250 ms, asi que en la ventana de 0.60 s caben tres
        // notas suyas a la vez.
        var pend = new[]
        {
            Nota(10.000, bombo), Nota(10.250, bombo), Nota(10.500, bombo), Nota(10.750, bombo),
        };
        int cursor = 0;
        var destino = new double[4];

        int cuantas = AroDeNota.Proximas(bombo, ref cursor, pend, 9.95, 0.60f, destino);

        Assert.AreEqual(3, cuantas,
            "A 0.60 s de ventana entran las de 10.000, 10.250 y 10.500. La de 10.750 queda "
            + "a 0.80 s y todavia no.");
        Assert.AreEqual(10.000, destino[0], 1e-9);
        Assert.AreEqual(10.250, destino[1], 1e-9);
        Assert.AreEqual(10.500, destino[2], 1e-9);
    }

    [Test]
    public void LasDevuelveEnOrdenDeLaMasProximaALaMasLejana()
    {
        // El orden importa: el aro se cierra hacia dentro, asi que la capa 0 es el aro mas
        // pequeno. Si llegaran desordenadas, el radio dejaria de decir cual va primero.
        var pend = new[] { Nota(10.0, bombo), Nota(10.3, bombo) };
        int cursor = 0;
        var destino = new double[4];

        AroDeNota.Proximas(bombo, ref cursor, pend, 9.9, 0.60f, destino);

        Assert.Less(destino[0], destino[1]);
    }

    [Test]
    public void NoMezclaPiezasAlAcumular()
    {
        var pend = new[]
        {
            Nota(10.0, bombo), Nota(10.1, tarola), Nota(10.2, bombo), Nota(10.3, tarola),
        };
        int cursor = 0;
        var destino = new double[4];

        int cuantas = AroDeNota.Proximas(bombo, ref cursor, pend, 9.9, 0.60f, destino);

        Assert.AreEqual(2, cuantas);
        Assert.AreEqual(10.0, destino[0], 1e-9);
        Assert.AreEqual(10.2, destino[1], 1e-9);
    }

    [Test]
    public void NoEscribeMasAllaDelBufferQueLePasan()
    {
        // Si hay mas notas que capas, se descartan las de mas en vez de desbordar. El
        // componente lo anota en la Traza, que es lo que convierte "falta un aro" en algo
        // legible desde el visor.
        var pend = new[] { Nota(10.0, bombo), Nota(10.2, bombo), Nota(10.4, bombo) };
        int cursor = 0;
        var destino = new double[2];

        int cuantas = AroDeNota.Proximas(bombo, ref cursor, pend, 9.9, 0.60f, destino);

        Assert.AreEqual(2, cuantas);
    }

    [Test]
    public void UnaNotaJuzgadaNoOcupaCapa()
    {
        // Acertar una nota no debe dejar un hueco entre los aros de las que quedan: la capa 0
        // tiene que pasar a ser la siguiente viva.
        var pend = new[]
        {
            Nota(10.0, bombo, juzgada: true), Nota(10.25, bombo), Nota(10.5, bombo),
        };
        int cursor = 0;
        var destino = new double[4];

        int cuantas = AroDeNota.Proximas(bombo, ref cursor, pend, 9.95, 0.60f, destino);

        Assert.AreEqual(2, cuantas);
        Assert.AreEqual(10.25, destino[0], 1e-9);
    }

    [Test]
    public void LaVentanaDeCeroSeisCubreElPeorDoble()
    {
        // El doble mas apretado de todo el material es el bombo de 04_Rock_120 a 250 ms. Las
        // capas afinadas tienen que alcanzar para el, o volvemos al defecto de partida.
        const double Doble = 0.250;
        int caben = (int)(AroDeNota.Afinado.Anticipacion / Doble) + 1;

        Assert.GreaterOrEqual(AroDeNota.Afinado.Capas, caben,
            $"Con {AroDeNota.Afinado.Anticipacion} s de ventana y dobles de {Doble * 1000} ms "
            + $"caben {caben} notas de la misma pieza, y hay {AroDeNota.Afinado.Capas} capas.");
    }

    [Test]
    public void SinPiezaNoHayAro()
    {
        var pend = new[] { Nota(10.0, bombo) };
        int cursor = 0;

        Assert.Less(AroDeNota.ProximaNota(null, ref cursor, pend, 9.5, 1.5f), 0.0);
    }
}
