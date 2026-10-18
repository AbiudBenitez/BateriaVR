using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.XR;

/// Decide si el tutorial se ve, sin necesidad de menú.
///
/// SE MARCA CON UN ARCHIVO, NO CON PlayerPrefs.
///
/// Los PlayerPrefs de una build de Android viven dentro del visor y no se pueden borrar desde
/// el editor ni con adb sin permisos de root. La primera versión los usaba, y al completarse
/// el tutorial una vez quedó imposible volver a verlo: el menú del editor borraba los del
/// editor, que no son los mismos. Un archivo en persistentDataPath se borra con `adb shell rm`
/// —y con `quest.sh tutorial`—, que es lo que hace esto probable.
///
/// Dos vías para verlo:
///   · Mientras el archivo no exista, automáticamente.
///   · Manteniendo el gatillo durante la ventana de arranque, para repetirlo.
public sealed class ArranqueTutorial : MonoBehaviour
{
    const string Marca = "tutorial_visto.txt";

    [SerializeField] TutorialRunner tutorial;

    [SerializeField, Tooltip("Objeto con el aviso de que se está pidiendo el tutorial. Se " +
                             "enciende mientras el gatillo está pulsado.")]
    GameObject aviso;

    [SerializeField, Tooltip("Segundos que hay que mantener el gatillo para repetir el tutorial.")]
    float mantener = 2f;

    [SerializeField, Tooltip("Cuánto tiempo se acepta el gesto desde que arranca la escena. " +
                             "Generoso a propósito: con cuatro segundos no daba tiempo a " +
                             "ponerse el visor y reaccionar, y el gesto no servía para nada.")]
    float ventana = 20f;

    public static string RutaDeLaMarca => Path.Combine(Application.persistentDataPath, Marca);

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

        bool visto = File.Exists(RutaDeLaMarca);
        Debug.Log($"[ArranqueTutorial] marca={(visto ? "existe" : "NO existe")} en " +
                  $"{RutaDeLaMarca}");

        if (!visto)
        {
            Debug.Log("[ArranqueTutorial] Arrancando el tutorial.");
            tutorial.Comenzar();
            yield break;
        }

        Debug.Log($"[ArranqueTutorial] Manten el gatillo {mantener:F0} s dentro de los " +
                  $"proximos {ventana:F0} s para repetirlo.");
        yield return EsperarElGesto();
    }

    IEnumerator EsperarElGesto()
    {
        // Esperar a que los controles existan. En los primeros fotogramas de una build el
        // subsistema de entrada todavía no los ha enumerado, y leer el gatillo ahí devuelve
        // false siempre: la ventana se consumía sin que el gesto pudiera funcionar.
        float limite = Time.unscaledTime + 5f;
        while (Time.unscaledTime < limite && !HayControles()) yield return null;

        if (!HayControles())
            Debug.LogWarning("[ArranqueTutorial] No veo controles tras 5 s. El gesto para " +
                             "repetir el tutorial no va a funcionar.");

        float pulsado = 0f;
        float hasta = Time.unscaledTime + ventana;

        while (Time.unscaledTime < hasta)
        {
            bool gatillo = Gatillo();
            if (aviso != null) aviso.SetActive(gatillo);

            pulsado = gatillo ? pulsado + Time.unscaledDeltaTime : 0f;
            if (pulsado >= mantener)
            {
                if (aviso != null) aviso.SetActive(false);
                Debug.Log("[ArranqueTutorial] Gesto reconocido: repitiendo el tutorial.");
                tutorial.Comenzar();
                yield break;
            }
            yield return null;
        }

        if (aviso != null) aviso.SetActive(false);
        Debug.Log($"[ArranqueTutorial] Pasaron {ventana:F0} s sin el gesto. Al juego.");
    }

    static bool HayControles()
        => InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).isValid
        || InputDevices.GetDeviceAtXRNode(XRNode.RightHand).isValid;

    static bool Gatillo() => Pulsado(XRNode.LeftHand) || Pulsado(XRNode.RightHand);

    static bool Pulsado(XRNode nodo)
    {
        var d = InputDevices.GetDeviceAtXRNode(nodo);
        if (!d.isValid) return false;

        // Se acepta el botón O el eje por encima de medio recorrido. En algunos controles el
        // botón solo se activa al fondo del todo, y pedir el fondo durante dos segundos
        // seguidos es incómodo.
        if (d.TryGetFeatureValue(CommonUsages.triggerButton, out bool b) && b) return true;
        return d.TryGetFeatureValue(CommonUsages.trigger, out float v) && v > 0.5f;
    }
}
