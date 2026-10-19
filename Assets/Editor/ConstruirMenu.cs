using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Construye los pads del menú y cablea el flujo entero.
///
/// La disposición NO está puesta a ojo. La separación entre centros se calcula igual que se
/// calculó la del crash: a 0.55 m y ±35° quedan 0.331 m entre adyacentes, sobre los 0.320 que
/// exige el radio del pad más la holgura mínima.
///
/// La primera versión del diseño ponía ±26° a 0.45 m, que da 0.202 m: los tres pads se
/// solapaban y un golpe en la zona común habría disparado dos acciones.
public static class ConstruirMenu
{
    const float Radio = 0.55f;
    const float Altura = 0.95f;
    const float Separacion = 35f;

    static readonly (string etiqueta, EstadoApp.Evento accion, float grados)[] Opciones =
    {
        ("TUTORIAL", EstadoApp.Evento.PedirTutorial, -Separacion),
        ("TOCAR",    EstadoApp.Evento.PedirTocar,     0f),
        ("SALIR",    EstadoApp.Evento.PedirSalir,     Separacion),
    };

    [MenuItem("Batería/Construir menú")]
    public static void Construir()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var raices = escena.GetRootGameObjects();

        var fanout = raices.SelectMany(g => g.GetComponentsInChildren<DrumHitFanout>(true))
                           .FirstOrDefault();
        if (fanout == null)
        {
            EditorUtility.DisplayDialog("Batería",
                "No hay DrumHitFanout en la escena. Construye el kit antes que el menú.",
                "Vale");
            return;
        }

        var previo = raices.FirstOrDefault(g => g.name == "Menu");
        if (previo != null) Object.DestroyImmediate(previo);

        var raiz = new GameObject("Menu");
        var creados = new System.Collections.Generic.List<DrumPad>();
        var opciones = new System.Collections.Generic.List<PadDeMenu>();

        foreach (var (etiqueta, accion, grados) in Opciones)
        {
            var go = new GameObject($"Pad{etiqueta.Replace(" ", "")}");
            go.transform.SetParent(raiz.transform, false);

            float a = grados * Mathf.Deg2Rad;
            go.transform.position = new Vector3(Mathf.Sin(a) * Radio, Altura, Mathf.Cos(a) * Radio);

            var pad = go.AddComponent<DrumPad>();
            var opcion = go.AddComponent<PadDeMenu>();

            var so = new SerializedObject(opcion);
            so.FindProperty("accion").enumValueIndex = (int)accion;
            so.FindProperty("etiqueta").stringValue = etiqueta;
            so.ApplyModifiedProperties();

            creados.Add(pad);
            opciones.Add(opcion);
        }

        var host = raices.FirstOrDefault(g => g.name == "Flujo") ?? new GameObject("Flujo");
        var menuPads = host.GetComponent<MenuPads>() ?? host.AddComponent<MenuPads>();
        var panel = host.GetComponent<PanelResultados>() ?? host.AddComponent<PanelResultados>();
        var flujo = host.GetComponent<FlujoApp>() ?? host.AddComponent<FlujoApp>();

        // --- Las piezas que FlujoApp necesita ------------------------------------------
        //
        // Se cablean aquí porque son ocho referencias y basta olvidar una para que el flujo se
        // quede a medias. El aviso de Awake lo diría, pero solo al arrancar en el visor.
        var kitPads = raices.SelectMany(g => g.GetComponentsInChildren<DrumPad>(true))
                            .Where(p => p.GetComponent<PadDeMenu>() == null)
                            .ToArray();
        var raizKit = kitPads.Length > 0 ? kitPads[0].transform.root.gameObject : null;
        var spawner = raices.SelectMany(g => g.GetComponentsInChildren<NoteSpawner>(true))
                            .FirstOrDefault();
        var marcador = raices.SelectMany(g => g.GetComponentsInChildren<Scoreboard>(true))
                             .FirstOrDefault();
        var tutorial = raices.SelectMany(g => g.GetComponentsInChildren<TutorialRunner>(true))
                             .FirstOrDefault();

        var sf2 = new SerializedObject(flujo);
        sf2.FindProperty("kit").objectReferenceValue = raizKit;
        sf2.FindProperty("menu").objectReferenceValue = raiz;
        sf2.FindProperty("notas").objectReferenceValue = spawner != null ? spawner.gameObject : null;
        sf2.FindProperty("tutorial").objectReferenceValue = tutorial;
        sf2.FindProperty("menuPads").objectReferenceValue = menuPads;
        sf2.FindProperty("spawner").objectReferenceValue = spawner;
        sf2.FindProperty("marcador").objectReferenceValue = marcador;
        sf2.FindProperty("panel").objectReferenceValue = panel;
        sf2.FindProperty("padIzquierdo").objectReferenceValue = opciones[0];
        sf2.FindProperty("padCentral").objectReferenceValue = opciones[1];
        sf2.FindProperty("padDerecho").objectReferenceValue = opciones[2];
        sf2.ApplyModifiedProperties();

        // El panel se ancla al kit: pegado a la camara estorbaria al mirar a otro lado.
        if (raizKit != null)
        {
            var sp = new SerializedObject(panel);
            sp.FindProperty("ancla").objectReferenceValue = raizKit.transform;
            sp.ApplyModifiedProperties();
        }

        // --- MenuPads al fanout ---------------------------------------------------------
        var sf = new SerializedObject(fanout);
        var targets = sf.FindProperty("targets");
        bool ya = Enumerable.Range(0, targets.arraySize)
            .Any(i => targets.GetArrayElementAtIndex(i).objectReferenceValue == menuPads);
        if (!ya)
        {
            targets.arraySize++;
            targets.GetArrayElementAtIndex(targets.arraySize - 1).objectReferenceValue = menuPads;
            sf.ApplyModifiedProperties();
        }

        // --- Los pads del menu tambien los tiene que ver el StickTracker -----------------
        foreach (var t in raices.SelectMany(g => g.GetComponentsInChildren<StickTracker>(true)))
        {
            var st = new SerializedObject(t);
            var arr = st.FindProperty("pads");
            var presentes = Enumerable.Range(0, arr.arraySize)
                .Select(i => arr.GetArrayElementAtIndex(i).objectReferenceValue)
                .ToHashSet();
            foreach (var pad in creados)
            {
                if (presentes.Contains(pad)) continue;
                arr.arraySize++;
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = pad;
            }
            st.ApplyModifiedProperties();
        }

        // --- Fuera el andamio -----------------------------------------------------------
        int retirados = 0;
        foreach (var a in raices.SelectMany(g => g.GetComponentsInChildren<ArranqueDePrueba>(true)))
        {
            Object.DestroyImmediate(a);
            retirados++;
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Selection.activeGameObject = host;

        float sep = 2f * Radio * Mathf.Sin(Separacion * Mathf.Deg2Rad / 2f);
        var faltan = new System.Collections.Generic.List<string>();
        if (raizKit == null) faltan.Add("el kit");
        if (spawner == null) faltan.Add("el spawner");
        if (marcador == null) faltan.Add("el marcador");
        if (tutorial == null) faltan.Add("el tutorial");

        string msg =
            $"Menú construido:\n\n" +
            $"  {Opciones.Length} pads a {Radio:F2} m, ±{Separacion:F0}°\n" +
            $"  separación entre adyacentes: {sep:F3} m\n" +
            $"  MenuPads añadido al fanout\n" +
            $"  {creados.Count} pads añadidos a los StickTracker\n" +
            $"  FlujoApp cableado\n" +
            (retirados > 0 ? $"  {retirados} ArranqueDePrueba retirados: su trabajo lo hace FlujoApp\n" : "");
        if (faltan.Count > 0)
            msg += $"\nFALTA en la escena: {string.Join(", ", faltan)}. " +
                   "Cablea esos campos a mano en FlujoApp.";

        Debug.Log("[ConstruirMenu] " + msg.Replace("\n", " "), host);
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
    }
}
