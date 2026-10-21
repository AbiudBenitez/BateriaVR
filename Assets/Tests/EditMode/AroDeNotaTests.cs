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
    public void SinPiezaNoHayAro()
    {
        var pend = new[] { Nota(10.0, bombo) };
        int cursor = 0;

        Assert.Less(AroDeNota.ProximaNota(null, ref cursor, pend, 9.5, 1.5f), 0.0);
    }
}
