using NUnit.Framework;
using UnityEngine.XR;

/// Qué destinos del fanout filtran los golpes sintéticos del tutorial.
///
/// REGLA GENERAL: todo destino que MIDA al jugador filtra por mano; los que solo dan
/// realimentación —voz, visual, lectura en pantalla— no, porque la demostración tiene que
/// sonar y verse exactamente igual que un golpe real.
///
/// La primera prueba del tutorial en el visor recorrió los cuatro pasos en 1.01 segundos
/// porque el conductor contaba sus propias demostraciones. El filtro existía ya en el
/// háptico; faltaba en el conductor, en el marcador y en la sonda de latencia.
public class HapticSinkTests
{
    [Test]
    public void LasManosSiProducenHaptico()
    {
        Assert.IsTrue(HapticSink.VieneDeUnaMano(XRNode.LeftHand));
        Assert.IsTrue(HapticSink.VieneDeUnaMano(XRNode.RightHand));
    }

    [Test]
    public void LaCabezaNoProduceHaptico()
    {
        Assert.IsFalse(HapticSink.VieneDeUnaMano(XRNode.Head),
                       "Las demostraciones del tutorial se marcan con XRNode.Head. Si "
                       + "vibraran, el usuario sentiria que ha golpeado el y la demostracion "
                       + "dejaria de distinguirse de su propio turno.");
    }

    [Test]
    public void LosDestinosQueMidenAlJugadorFiltranPorMano()
    {
        // Esta prueba no ejecuta los destinos —son MonoBehaviour y necesitan escena—, pero
        // comprueba que el filtro sigue escrito en ellos. Si alguien lo quita, el tutorial
        // vuelve a completarse solo y las metricas de sesion cuentan golpes que nadie dio.
        string[] midenAlJugador =
        {
            "Assets/Scripts/Tutorial/TutorialRunner.cs",
            "Assets/Scripts/Drum/Scoreboard.cs",
            "Assets/Scripts/Drum/LatencyProbe.cs",
            "Assets/Scripts/Drum/HapticSink.cs",
        };

        foreach (var ruta in midenAlJugador)
        {
            string completa = System.IO.Path.Combine(
                System.IO.Directory.GetCurrentDirectory(), ruta);
            Assert.IsTrue(System.IO.File.Exists(completa), $"No encuentro {ruta}");
            string texto = System.IO.File.ReadAllText(completa);
            Assert.IsTrue(texto.Contains("VieneDeUnaMano"),
                          $"{ruta} mide al jugador y ya no filtra los golpes sinteticos del "
                          + "tutorial: contaria demostraciones como golpes del usuario.");
        }
    }

    [Test]
    public void LosDestinosDeRealimentacionNoFiltran()
    {
        // DrumVoice tiene que sonar en las demostraciones: es justo lo que hace que el
        // tutorial ensene lo mismo que el jugador va a oir.
        string ruta = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(),
                                             "Assets/Scripts/Drum/DrumVoice.cs");
        string texto = System.IO.File.ReadAllText(ruta);
        Assert.IsFalse(texto.Contains("VieneDeUnaMano"),
                       "DrumVoice no debe filtrar: sin su sonido la demostracion no ensena "
                       + "nada.");
    }
}
