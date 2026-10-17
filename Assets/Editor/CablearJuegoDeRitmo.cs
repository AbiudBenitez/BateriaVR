using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Cablea los componentes del juego de ritmo en la escena abierta.
///
/// Se hace por menú y no a mano porque cablear siete campos en el inspector es justo donde se
/// cuelan los errores: la primera vez quedaron seis vacíos y el Scoreboard fuera del fanout, de
/// modo que los golpes se habrían detectado y descartado en silencio — el mismo defecto del
/// 16 de septiembre.
public static class CablearJuegoDeRitmo
{
    [MenuItem("Batería/Cablear juego de ritmo")]
    public static void Cablear()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        T Buscar<T>() where T : Object =>
            escena.GetRootGameObjects()
                  .SelectMany(g => g.GetComponentsInChildren<T>(true))
                  .FirstOrDefault();

        var reloj   = Buscar<MusicalClock>();
        var spawner = Buscar<NoteSpawner>();
        var marcador = Buscar<Scoreboard>();
        var arranque = Buscar<ArranqueDePrueba>();
        var fanout  = Buscar<DrumHitFanout>();

        var faltan = new System.Collections.Generic.List<string>();
        if (reloj == null)    faltan.Add("MusicalClock");
        if (spawner == null)  faltan.Add("NoteSpawner");
        if (marcador == null) faltan.Add("Scoreboard");
        if (fanout == null)   faltan.Add("DrumHitFanout");
        if (faltan.Count > 0)
        {
            EditorUtility.DisplayDialog("Batería",
                "Faltan componentes en la escena:\n\n  " + string.Join("\n  ", faltan) +
                "\n\nAñádelos primero a un GameObject.", "Vale");
            return;
        }

        var hechos = new System.Collections.Generic.List<string>();

        // El AudioSource tiene que estar en el MISMO objeto que el reloj: si hubiera varios en
        // la escena, tomar el primero que aparezca podría agarrar el de otra cosa.
        var fuente = reloj.GetComponent<AudioSource>();
        if (fuente == null)
        {
            fuente = reloj.gameObject.AddComponent<AudioSource>();
            hechos.Add("AudioSource añadido al objeto del reloj");
        }
        fuente.playOnAwake = false;      // la canción se AGENDA, nunca se reproduce sola
        fuente.spatialBlend = 0f;
        fuente.loop = false;

        var bmSpawner = new SerializedObject(spawner);
        var bm = bmSpawner.FindProperty("beatmap").objectReferenceValue as Beatmap;
        if (bm != null && bm.pista != null && fuente.clip != bm.pista)
        {
            fuente.clip = bm.pista;
            hechos.Add($"clip del AudioSource = {bm.pista.name}");
        }
        if (bm != null)
        {
            var soReloj = new SerializedObject(reloj);
            soReloj.FindProperty("bpm").doubleValue = bm.bpm;
            soReloj.FindProperty("pulsosPorCompas").intValue = bm.pulsosPorCompas;
            soReloj.FindProperty("musica").objectReferenceValue = fuente;
            soReloj.ApplyModifiedPropertiesWithoutUndo();
            hechos.Add($"reloj: música, BPM {bm.bpm}, compás de {bm.pulsosPorCompas}");
        }

        bmSpawner.FindProperty("reloj").objectReferenceValue = reloj;
        bmSpawner.ApplyModifiedPropertiesWithoutUndo();
        hechos.Add("spawner: reloj");

        // El texto: se reutiliza el del indicador de golpes si existe, para no tapar la vista
        // con dos paneles.
        var texto = Buscar<TMP_Text>();
        var soMarc = new SerializedObject(marcador);
        soMarc.FindProperty("spawner").objectReferenceValue = spawner;
        soMarc.FindProperty("reloj").objectReferenceValue = reloj;
        if (texto != null) soMarc.FindProperty("texto").objectReferenceValue = texto;
        soMarc.ApplyModifiedPropertiesWithoutUndo();
        hechos.Add(texto != null
            ? $"marcador: spawner, reloj, texto ({texto.name})"
            : "marcador: spawner y reloj. SIN TEXTO: no se verá el resultado");

        if (arranque != null)
        {
            var soArr = new SerializedObject(arranque);
            soArr.FindProperty("spawner").objectReferenceValue = spawner;
            // El reloj se deja vacío a propósito: el spawner lo arranca por dentro DESPUÉS de
            // preparar las notas. Arrancarlo por separado las dejaría contra otro origen.
            soArr.FindProperty("reloj").objectReferenceValue = null;
            soArr.ApplyModifiedPropertiesWithoutUndo();
            hechos.Add("arranque: spawner (el reloj lo lanza el spawner)");
        }

        // Sin esto el golpe se detecta y se descarta en silencio.
        var soFan = new SerializedObject(fanout);
        var arr = soFan.FindProperty("targets");
        bool ya = Enumerable.Range(0, arr.arraySize)
            .Any(i => arr.GetArrayElementAtIndex(i).objectReferenceValue == marcador);
        if (!ya)
        {
            arr.arraySize++;
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = marcador;
            soFan.ApplyModifiedPropertiesWithoutUndo();
            hechos.Add("Scoreboard REGISTRADO en el DrumHitFanout");
        }
        else hechos.Add("Scoreboard ya estaba en el fanout");

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        string msg = "Cableado:\n\n  " + string.Join("\n  ", hechos) +
                     "\n\nEscena guardada. Dale Play.";
        Debug.Log("[CablearJuegoDeRitmo] " + msg.Replace("\n", " "));
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
    }
}
