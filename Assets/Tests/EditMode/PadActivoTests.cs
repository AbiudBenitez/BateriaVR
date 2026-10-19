using NUnit.Framework;
using UnityEngine;

/// Un pad apagado no puede responder a un golpe.
///
/// El flujo enciende y apaga grupos de pads —el kit durante el menú, el menú durante la
/// partida— y eso solo funciona si el detector respeta el apagado.
public class PadActivoTests
{
    GameObject go;

    [TearDown]
    public void Limpiar()
    {
        if (go != null) Object.DestroyImmediate(go);
    }

    [Test]
    public void UnPadApagadoNoSeEvalua()
    {
        go = new GameObject("Pad");
        var pad = go.AddComponent<DrumPad>();
        go.SetActive(false);

        Assert.IsFalse(StickTracker.PadActivo(pad),
                       "Un pad apagado tiene que quedar fuera: si no, el menu seguiria "
                       + "sonando durante la partida, invisible.");
    }

    [Test]
    public void UnPadEncendidoSiSeEvalua()
    {
        go = new GameObject("Pad");
        var pad = go.AddComponent<DrumPad>();

        Assert.IsTrue(StickTracker.PadActivo(pad));
    }

    [Test]
    public void UnPadNuloNoSeEvalua()
    {
        Assert.IsFalse(StickTracker.PadActivo(null),
                       "Un hueco en el array no puede reventar el bucle del golpe.");
    }
}
