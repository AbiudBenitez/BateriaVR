using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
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

    /// Le da cuerpo visible y rótulo a un pad de menú.
    ///
    /// SIN ESTO EL MENU ERA INVISIBLE. Un DrumPad es solo lógica: el radio, la normal y el
    /// plano armado. Los pads del kit reciben su geometría de PadVisual; estos no tenían
    /// ninguna, así que el menú se encendía correctamente —el log lo confirmó con
    /// «[FlujoApp] -> Menu»— y no había nada que ver.
    static void DarleForma(GameObject pad, string etiqueta)
    {
        const float Radio = 0.15f;      // el mismo que DrumPad usa por defecto

        var disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disco.name = "Disco";
        disco.transform.SetParent(pad.transform, false);
        // Plano y ancho: un cilindro de altura 0.01 se lee como botón, no como tambor.
        disco.transform.localScale = new Vector3(Radio * 2f, 0.01f, Radio * 2f);
        Object.DestroyImmediate(disco.GetComponent<Collider>());

        var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(sh) { name = "MenuPad" };
        var color = new Color(0.22f, 0.26f, 0.34f);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        disco.GetComponent<MeshRenderer>().sharedMaterial = mat;

        // El rótulo va ENCIMA del disco y mirando hacia arriba, que es desde donde se golpea.
        // Puesto de canto habría que agacharse para leerlo.
        var texto = new GameObject("Rotulo");
        texto.transform.SetParent(pad.transform, false);
        texto.transform.localPosition = new Vector3(0f, 0.012f, 0f);
        texto.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        var tmp = texto.AddComponent<TextMeshPro>();
        tmp.text = etiqueta;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 0.55f;
        tmp.color = new Color(0.92f, 0.96f, 1.00f);
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
    }

    /// Crea o recupera la pieza que suena al golpear una opción.
    ///
    /// Usa el StickClick del kit Red Zeppelin: es un clic de baqueta, no un tambor, así que se
    /// distingue del kit sin que haya que explicarlo.
    static DrumKitPiece PiezaDelClic()
    {
        const string Ruta = "Assets/Audio/Menu/ClicDeMenu.asset";

        var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio/Menu/Clic" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
            .Where(c => c != null)
            .OrderBy(c => c.name)
            .ToArray();
        if (clips.Length == 0) return null;

        var pieza = AssetDatabase.LoadAssetAtPath<DrumKitPiece>(Ruta);
        bool nueva = pieza == null;
        if (nueva) pieza = ScriptableObject.CreateInstance<DrumKitPiece>();

        pieza.nombrePieza = "ClicDeMenu";
        // Sin eje de intensidad: un botón no responde a la fuerza con la que se pulsa, y
        // hacerlo sugeriría que importa.
        pieza.rangoDeEnergia = 1f;
        pieza.nivelPieza = 0.6f;
        pieza.muestras = clips.Select(c => new DrumKitPiece.Muestra
        {
            clip = c,
            centroideHz = 0f,
            ganancia = 1f,
        }).ToArray();

        if (nueva) AssetDatabase.CreateAsset(pieza, Ruta);
        EditorUtility.SetDirty(pieza);
        AssetDatabase.SaveAssets();
        return pieza;
    }

    [MenuItem("Batería/Construir menú")]
    public static void Construir()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        GameObject[] raices = escena.GetRootGameObjects();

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

        // RELEER LAS RAICES TRAS DESTRUIR.
        //
        // `raices` se tomó antes del DestroyImmediate, así que contiene un GameObject ya
        // destruido. Recorrerlo después lanza MissingReferenceException, y no al construir el
        // menú la primera vez —cuando no hay nada que destruir— sino la SEGUNDA, que es
        // cuando alguien vuelve a ejecutarlo tras cambiar algo.
        raices = escena.GetRootGameObjects();

        // La pieza del clic. Los tres pads la COMPARTEN a propósito: lo que distingue una
        // opción de otra es su rótulo y su posición, no su sonido. Tres clics distintos
        // sugerirían al oído que son tres instrumentos.
        var clic = PiezaDelClic();
        if (clic == null)
        {
            EditorUtility.DisplayDialog("Batería",
                "No encuentro muestras en Assets/Audio/Menu/Clic. Sin pieza, los pads del " +
                "menú serían mudos: golpearlos no daría ninguna señal de que registraron.",
                "Vale");
            return;
        }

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
            var sp0 = new SerializedObject(pad);
            sp0.FindProperty("pieza").objectReferenceValue = clic;
            sp0.ApplyModifiedProperties();

            var opcion = go.AddComponent<PadDeMenu>();

            var so = new SerializedObject(opcion);
            so.FindProperty("accion").enumValueIndex = (int)accion;
            so.FindProperty("etiqueta").stringValue = etiqueta;
            so.ApplyModifiedProperties();

            DarleForma(go, etiqueta);

            creados.Add(pad);
            opciones.Add(opcion);
        }

        var host = raices.FirstOrDefault(g => g.name == "Flujo");
        if (host == null)
        {
            host = new GameObject("Flujo");
            raices = escena.GetRootGameObjects();   // el nuevo no estaba en la lista
        }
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
        sf2.FindProperty("tutorial").objectReferenceValue = tutorial;
        sf2.FindProperty("menuPads").objectReferenceValue = menuPads;
        sf2.FindProperty("spawner").objectReferenceValue = spawner;
        sf2.FindProperty("marcador").objectReferenceValue = marcador;
        sf2.FindProperty("panel").objectReferenceValue = panel;
        sf2.FindProperty("padIzquierdo").objectReferenceValue = opciones[0];
        sf2.FindProperty("padCentral").objectReferenceValue = opciones[1];
        sf2.FindProperty("padDerecho").objectReferenceValue = opciones[2];

        // EL PANEL DEL MARCADOR, QUE SE APAGA FUERA DE TOCANDO.
        //
        // FlujoApp ya lo hacia: la linea esta escrita y corre en cada transicion. Lo que faltaba
        // era pasarle el objeto, que estaba en cero. El tooltip del campo incluso decia ya que
        // en el menu o en el tutorial el marcador es ruido visual. Era intencion declarada sin
        // cablear.
        //
        // TIENE QUE SER EL PANEL, NO EL OBJETO DEL SCOREBOARD. Ese objeto lleva tambien
        // AudioSource, MusicalClock, NoteSpawner y JudgePopup: apagarlo impediria que la cancion
        // arrancase nunca, y el sintoma seria "TOCAR no hace nada", que no se parece a la causa.
        // Es el mismo defecto que ya documenta el comentario del grupo de notas en FlujoApp.
        var panelMarcador = marcador != null
            ? new SerializedObject(marcador).FindProperty("texto").objectReferenceValue as Component
            : null;
        sf2.FindProperty("marcadorVisible").objectReferenceValue =
            panelMarcador != null ? panelMarcador.gameObject : null;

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

            // PRIMERO SE PURGAN LAS REFERENCIAS MUERTAS.
            //
            // Al reconstruir el menú se destruyen los pads anteriores, pero el array del
            // tracker se queda con sus huecos. Sin esta limpieza cada reconstrucción añadía
            // tres entradas más: inofensivas en ejecución, porque PadActivo las descarta, pero
            // basura que crece y que acabó delatando la prueba LosTrackersConocenTodosLosPads
            // con "conoce 13 pads de 10".
            var vivos = Enumerable.Range(0, arr.arraySize)
                .Select(i => arr.GetArrayElementAtIndex(i).objectReferenceValue)
                .Where(o => o != null)
                .Distinct()
                .ToList();

            foreach (var pad in creados)
                if (!vivos.Contains(pad)) vivos.Add(pad);

            arr.arraySize = vivos.Count;
            for (int i = 0; i < vivos.Count; i++)
                arr.GetArrayElementAtIndex(i).objectReferenceValue = vivos[i];

            st.ApplyModifiedProperties();
        }

        // --- Fuera LOS DOS andamios -----------------------------------------------------
        //
        // ArranqueDePrueba arrancaba el juego y ArranqueTutorial arrancaba el tutorial. Los
        // dos hacen ahora lo que hace FlujoApp, y dejarlos puestos no es inofensivo: si
        // ArranqueTutorial sobrevive, el tutorial se arranca DOS VECES -una por el, otra por
        // el flujo, en un orden que Unity no garantiza- y el evento Terminado que el flujo
        // espera se pierde entre los dos guiones. Paso exactamente eso en la primera prueba.
        //
        // El gesto del gatillo que ArranqueTutorial ofrecia tampoco hace falta: el menu tiene
        // un pad que dice TUTORIAL.
        int retirados = 0;
        foreach (var a in raices.SelectMany(g => g.GetComponentsInChildren<ArranqueDePrueba>(true)))
        {
            Object.DestroyImmediate(a);
            retirados++;
        }
        foreach (var a in raices.SelectMany(g => g.GetComponentsInChildren<ArranqueTutorial>(true)))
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
            (retirados > 0 ? $"  {retirados} andamios retirados: su trabajo lo hace FlujoApp\n" : "");
        if (faltan.Count > 0)
            msg += $"\nFALTA en la escena: {string.Join(", ", faltan)}. " +
                   "Cablea esos campos a mano en FlujoApp.";

        Debug.Log("[ConstruirMenu] " + msg.Replace("\n", " "), host);
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
    }
}
