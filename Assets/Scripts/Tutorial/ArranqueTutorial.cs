using System.Collections;
using UnityEngine;
using UnityEngine.XR;

/// Decide si el tutorial se ve, sin necesidad de menú.
///
/// Dos vías:
///   · La primera vez que se abre la aplicación, automáticamente.
///   · Manteniendo el gatillo tres segundos durante el arranque, para repetirlo.
///
/// El gesto tiene aviso visible durante esos tres segundos, para que quien lo pulse sin querer
/// pueda soltar. Un gesto sin aviso es indistinguible de un fallo.
public sealed class ArranqueTutorial : MonoBehaviour
{
    const string Clave = "tutorial_visto";

    [SerializeField] TutorialRunner tutorial;

    [SerializeField, Tooltip("Objeto con el aviso de que se está pidiendo el tutorial. Se " +
                             "enciende mientras el gatillo está pulsado.")]
    GameObject aviso;

    [SerializeField, Tooltip("Segundos que hay que mantener el gatillo para repetir el tutorial.")]
    float mantener = 3f;

    void Awake()
    {
        if (tutorial == null)
            Debug.LogError($"[ArranqueTutorial] '{name}' no tiene tutorial asignado: nadie " +
                           "veria nunca el tutorial y no habria aviso de por que.", this);
        if (aviso != null) aviso.SetActive(false);
    }

    IEnumerator Start()
    {
        if (tutorial == null) yield break;

        if (PlayerPrefs.GetInt(Clave, 0) == 0)
        {
            tutorial.Comenzar();
            yield break;
        }

        yield return EsperarElGesto();
    }

    IEnumerator EsperarElGesto()
    {
        float pulsado = 0f;
        // Ventana para empezar a pulsar. Sin ella habria que tener el gatillo apretado desde
        // antes de que la escena cargue, que nadie acierta.
        float hasta = Time.unscaledTime + mantener + 1f;

        while (Time.unscaledTime < hasta)
        {
            bool gatillo = Gatillo();
            if (aviso != null) aviso.SetActive(gatillo);

            pulsado = gatillo ? pulsado + Time.unscaledDeltaTime : 0f;
            if (pulsado >= mantener)
            {
                if (aviso != null) aviso.SetActive(false);
                tutorial.Comenzar();
                yield break;
            }
            yield return null;
        }

        if (aviso != null) aviso.SetActive(false);
    }

    static bool Gatillo()
    {
        return Pulsado(XRNode.LeftHand) || Pulsado(XRNode.RightHand);
    }

    static bool Pulsado(XRNode nodo)
    {
        var d = InputDevices.GetDeviceAtXRNode(nodo);
        return d.isValid
            && d.TryGetFeatureValue(CommonUsages.triggerButton, out bool v)
            && v;
    }
}
