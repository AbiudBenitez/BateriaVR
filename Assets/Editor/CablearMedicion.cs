using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Monta las dos sondas de medición en la escena y les conecta lo que necesitan.
///
/// Se hace por menú y no a mano porque ambas dependen de referencias que es fácil olvidar:
/// LimiteSeguro sin pads no puede calcular el radio, y una sonda montada a medias falla en
/// silencio justo cuando se va a medir, que es el peor momento posible.
public static class CablearMedicion
{
    [MenuItem("Batería/Montar sondas de medición")]
    public static void Montar()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var raices = escena.GetRootGameObjects();

        var pads = raices.SelectMany(g => g.GetComponentsInChildren<DrumPad>(true)).ToArray();
        if (pads.Length == 0)
        {
            EditorUtility.DisplayDialog("Batería",
                "No hay pads en la escena. Abre la escena del kit antes de montar las sondas.",
                "Vale");
            return;
        }

        var host = raices.FirstOrDefault(g => g.name == "Medicion");
        if (host == null) host = new GameObject("Medicion");

        var hechos = new System.Collections.Generic.List<string>();

        // --- FPS ------------------------------------------------------------------------
        var fps = Object.FindFirstObjectByType<FpsProbe>();
        if (fps == null)
        {
            fps = host.AddComponent<FpsProbe>();
            hechos.Add("FpsProbe montado");
        }
        else hechos.Add("FpsProbe ya estaba");

        // --- Límite de seguridad ---------------------------------------------------------
        var lim = Object.FindFirstObjectByType<LimiteSeguro>();
        if (lim == null) lim = host.AddComponent<LimiteSeguro>();

        // El array de pads se rellena aquí: dejarlo vacío es el defecto que ya costó una
        // sesión entera con el DrumHitFanout, donde los golpes se descartaban sin un aviso.
        var so = new SerializedObject(lim);
        var arr = so.FindProperty("pads");
        arr.arraySize = pads.Length;
        for (int i = 0; i < pads.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = pads[i];
        so.ApplyModifiedProperties();
        hechos.Add($"LimiteSeguro con los {pads.Length} pads conectados");

        // --- Los diagnósticos que contaminan la medición ---------------------------------
        //
        // DiagnosticoMano imprime cada frame. A dos manos son 144 líneas por segundo, y cada
        // línea cuesta tiempo de CPU real en el visor: medirían su propio ruido.
        int callados = 0;
        foreach (var g in raices)
            foreach (var c in g.GetComponentsInChildren<MonoBehaviour>(true))
                if (c != null && c.enabled && c.GetType().Name.Contains("Diagnostico"))
                { c.enabled = false; callados++; }
        if (callados > 0) hechos.Add($"{callados} diagnósticos apagados: imprimen cada frame");

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Selection.activeGameObject = host;

        string msg = "Sondas montadas:\n\n  " + string.Join("\n  ", hechos) +
                     "\n\nEscena guardada. Ya puedes generar la build y medir en el visor.";
        Debug.Log("[Medicion] " + msg.Replace("\n", " "), host);
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
    }
}
