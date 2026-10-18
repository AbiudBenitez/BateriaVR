using NUnit.Framework;
using UnityEngine.XR;

/// El háptico solo puede responder a golpes que vengan de una mano.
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
}
