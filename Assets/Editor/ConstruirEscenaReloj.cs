using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Construye la escena de verificación del reloj musical.
///
/// Se hace por menú y no a mano por la misma razón que el resto de constructores del proyecto:
/// montar una escena a mano son diez pasos que nadie repite igual dos veces, y aquí basta con
/// que un campo quede sin asignar para que la sonda no reporte nada y parezca que el reloj
/// funciona.
public static class ConstruirEscenaReloj
{
    const string Ruta = "Assets/Scenes/Cap08_Reloj.unity";

    [MenuItem("Batería/Construir escena del reloj musical")]
    public static void Construir()
    {
        if (File.Exists(Ruta) &&
            !EditorUtility.DisplayDialog("Batería",
                $"{Ruta} ya existe.\n\n¿Reemplazarla?", "Reemplazar", "Cancelar"))
            return;

        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,
                                                 NewSceneMode.Single);

        // La cámara por defecto estorba: el XR Origin trae la suya y dos cámaras compiten.
        var camara = GameObject.Find("Main Camera");
        if (camara != null) Object.DestroyImmediate(camara);

        AnadirXROrigin();

        var go = new GameObject("Reloj");
        var fuente = go.AddComponent<AudioSource>();
        fuente.playOnAwake = false;          // la canción se AGENDA, no se reproduce sola
        fuente.spatialBlend = 0f;            // 2D: sin coste de espacialización
        fuente.loop = false;

        var reloj = go.AddComponent<MusicalClock>();
        var soReloj = new SerializedObject(reloj);
        soReloj.FindProperty("musica").objectReferenceValue = fuente;
        soReloj.ApplyModifiedPropertiesWithoutUndo();

        var sonda = go.AddComponent<ClockProbe>();
        var soSonda = new SerializedObject(sonda);
        soSonda.FindProperty("reloj").objectReferenceValue = reloj;
        soSonda.FindProperty("musica").objectReferenceValue = fuente;
        soSonda.ApplyModifiedPropertiesWithoutUndo();

        var arranque = go.AddComponent<ArranqueDePrueba>();
        var soArr = new SerializedObject(arranque);
        soArr.FindProperty("reloj").objectReferenceValue = reloj;
        soArr.ApplyModifiedPropertiesWithoutUndo();

        AudioClip pista = PrimeraPistaDisponible();
        if (pista != null) fuente.clip = pista;

        Directory.CreateDirectory(Path.GetDirectoryName(Ruta));
        EditorSceneManager.SaveScene(escena, Ruta);
        AssetDatabase.Refresh();

        var msg = new System.Text.StringBuilder();
        msg.AppendLine($"Escena creada: {Ruta}\n");
        msg.AppendLine("GameObject «Reloj» con AudioSource, MusicalClock, ClockProbe y "
                       + "ArranqueDePrueba, todos cableados.\n");
        if (pista != null)
            msg.AppendLine($"Pista asignada: {pista.name}\n\nAJUSTA EL BPM al real de esa "
                           + "pista antes de medir. Un BPM aproximado produce deriva que "
                           + "crece de forma sostenida, y eso es justo lo que la sonda "
                           + "reporta como fallo.");
        else
            msg.AppendLine("NO SE ENCONTRÓ NINGUNA PISTA. Arrastra un AudioClip al campo "
                           + "«clip» del AudioSource y ajusta el BPM.");
        msg.Append("\n\nDale Play y lee la consola.");

        Debug.Log("[ConstruirEscenaReloj] " + msg.ToString().Replace("\n", " "), go);
        EditorUtility.DisplayDialog("Batería", msg.ToString(), "Vale");
        Selection.activeGameObject = go;
    }

    /// El XR Origin no es imprescindible para medir deriva, pero sí para probar en el visor,
    /// que es donde el reloj de audio difiere del de la Mac.
    static void AnadirXROrigin()
    {
        string[] candidatos =
        {
            "Packages/com.unity.xr.interaction.toolkit/Runtime/Prefabs/XR Origin (VR).prefab",
            "Assets/Samples/XR Interaction Toolkit/3.6.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab",
        };
        foreach (string p in candidatos)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (prefab == null) continue;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;   // nunca inclinado: ver EscenaRigTests
            return;
        }
        Debug.LogWarning("[ConstruirEscenaReloj] No encontré un prefab de XR Origin. " +
                         "La escena mide la deriva igual, pero habrá que añadirlo para " +
                         "probar en el visor.");
    }

    /// Cualquier clip sirve para medir deriva; se prefiere uno que parezca música y no un
    /// golpe suelto del kit.
    static AudioClip PrimeraPistaDisponible()
    {
        var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => !p.Contains("/Audio/Kit/"))      // los del kit son golpes, no pistas
            .ToArray();

        foreach (string p in guids)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
            if (c != null && c.length > 20f) return c;   // al menos 20 s para ver deriva
        }
        return guids.Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                    .FirstOrDefault(c => c != null);
    }
}
