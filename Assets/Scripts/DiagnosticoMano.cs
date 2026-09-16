using UnityEngine;
using UnityEngine.XR;

/// Imprime en pantalla lo que reporta el control. Sirve para confirmar que el tracking llega
/// antes de construir nada encima.
public sealed class DiagnosticoMano : MonoBehaviour
{
    [SerializeField] XRNode hand = XRNode.RightHand;

    void Update()
    {
        var device = InputDevices.GetDeviceAtXRNode(hand);
        if (!device.isValid) { Debug.Log("control no válido"); return; }

        device.TryGetFeatureValue(CommonUsages.deviceVelocity, out Vector3 v);
        device.TryGetFeatureValue(CommonUsages.triggerButton,  out bool gatillo);

        if (gatillo && device.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
            device.SendHapticImpulse(0u, 0.5f, 0.05f);

        Debug.Log($"velocidad {v.magnitude:F2} m/s");
    }
}