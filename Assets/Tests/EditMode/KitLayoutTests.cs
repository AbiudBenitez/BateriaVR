using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Invariantes de la disposición del kit.
///
/// Existen por un defecto real: las seis piezas se colocaron en un arco plano de ±65° y las
/// CINCO parejas adyacentes se solapaban — Tarola y Bombo por 8 cm. Un golpe en la zona
/// compartida disparaba los dos pads, o sea dos piezas de un solo golpe, que es exactamente lo
/// que el entregable del 21-sep se compromete a que no pase: "cada golpe se registra con su
/// pieza".
///
/// El error no estaba en el tamaño del pad sino en elegir ángulos sin comprobar la cuerda
/// contra el diámetro. Estas pruebas lo comprueban.
public class KitLayoutTests
{
    const string Ruta = "Assets/Scenes/Cap04_Pad.unity";
    const float HolguraMinima = 0.02f;

    Scene escena;
    DrumPad[] pads;

    [SetUp]
    public void Abrir()
    {
        if (!System.IO.File.Exists(Ruta)) Assert.Ignore($"No existe {Ruta}.");
        escena = EditorSceneManager.OpenScene(Ruta, OpenSceneMode.Additive);
        pads = escena.GetRootGameObjects()
                     .SelectMany(g => g.GetComponentsInChildren<DrumPad>(true))
                     .ToArray();
    }

    [TearDown]
    public void Cerrar()
    {
        if (escena.IsValid()) EditorSceneManager.CloseScene(escena, true);
    }

    [Test]
    public void NingunParDePadsSeSolapa()
    {
        if (pads.Length < 2) Assert.Ignore("Hace falta más de un pad para que haya solapes.");

        // SE COMPARA DENTRO DE CADA GRUPO, no todos contra todos.
        //
        // El flujo de la aplicación enciende y apaga grupos enteros: el kit durante la
        // partida, el menú durante el menú, y nunca los dos a la vez. Dos pads que no pueden
        // recibir el mismo golpe no se solapan en ningún sentido que importe, y exigirlo
        // obligaría a colocar el menú en un hueco libre del espacio: retorcer la disposición
        // para satisfacer la prueba en vez de al revés.
        foreach (var grupo in pads.GroupBy(p => p.transform.root))
        {
            var g = grupo.ToArray();
            for (int i = 0; i < g.Length; i++)
                for (int j = i + 1; j < g.Length; j++)
                {
                    float d = Vector3.Distance(g[i].Center, g[j].Center);
                    float necesita = g[i].Radius + g[j].Radius + HolguraMinima;
                    Assert.GreaterOrEqual(d, necesita,
                        $"'{g[i].name}' y '{g[j].name}' están a {d:F3} m y necesitan " +
                        $"{necesita:F3} m. Un golpe entre los dos dispararía AMBOS: sonarían " +
                        "dos piezas de un solo golpe.");
                }
        }
    }

    [Test]
    public void CadaPadTieneSuPropiaPieza()
    {
        if (pads.Length < 2) Assert.Ignore("Escena de un solo pad.");

        // Solo los pads del KIT. Los del menú son botones, no instrumentos: los tres comparten
        // un mismo clic a propósito, porque lo que distingue una opción de otra es su rótulo y
        // su posición, no su sonido. Darles una pieza distinta a cada uno sugeriría al oído
        // que son tres instrumentos.
        var delKit = pads.Where(p => p.GetComponent<PadDeMenu>() == null).ToArray();
        if (delKit.Length < 2) Assert.Ignore("No hay pads de kit suficientes.");

        var conPieza = delKit.Where(p => p.Pieza != null).ToArray();
        Assert.AreEqual(delKit.Length, conPieza.Length,
            "Hay pads sin DrumKitPiece asignada: sus golpes no sabrían qué instrumento son. " +
            $"Sin pieza: {string.Join(", ", delKit.Where(p => p.Pieza == null).Select(p => p.name))}");

        var repetidas = conPieza.GroupBy(p => p.Pieza).Where(g => g.Count() > 1).ToArray();
        Assert.IsEmpty(repetidas,
            "Dos pads comparten la misma pieza: " +
            string.Join(" · ", repetidas.Select(g => $"{g.Key.name} en {string.Join(", ", g.Select(p => p.name))}")));
    }

    [Test]
    public void LosTrackersConocenTodosLosPads()
    {
        if (pads.Length < 2) Assert.Ignore("Escena de un solo pad.");

        var trackers = escena.GetRootGameObjects()
                             .SelectMany(g => g.GetComponentsInChildren<StickTracker>(true))
                             .ToArray();
        Assert.IsNotEmpty(trackers, "No hay ningún StickTracker en la escena.");

        foreach (var t in trackers)
        {
            var arr = new SerializedObject(t).FindProperty("pads");
            Assert.AreEqual(pads.Length, arr.arraySize,
                $"'{t.name}' conoce {arr.arraySize} pads de {pads.Length}. Los que le falten " +
                "no suenan con esa mano, y el síntoma parece un problema de audio.");
        }
    }

    /// Un armDistance de cero apaga la predicción SIN DECIR NADA.
    ///
    /// Pasó: los seis pads quedaron en cero porque ConstruirKit toma un pad existente como
    /// plantilla y el original tenía cero. El sistema seguía sonando, así que nadie lo notó;
    /// solo se vio al revisar el JSON del LatencyProbe, donde 419 de 419 golpes salían como
    /// agendas tardías con una mediana de -6.9 ms — medio frame a 72 Hz, la firma exacta de
    /// la cuantización de frame sin predicción.
    ///
    /// El hito Go/No-Go se midió CON predicción. Si se apaga, aquel p90 de +4.07 ms deja de
    /// describir lo que hace el sistema.
    [Test]
    public void NingunPadTieneLaPrediccionApagada()
    {
        foreach (var pad in pads)
            Assert.Greater(pad.ArmDistance, 0f,
                $"'{pad.name}' tiene armDistance = 0: el plano armado coincide con el de golpe, " +
                "así que el instante de impacto se calcula en el pasado y el audio nunca se " +
                "agenda. Suena igual, pero con la latencia de un frame encima.");
    }
}
