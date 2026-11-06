using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine;

/// Construye los pads del menú y cablea el flujo entero.
///
/// La disposición NO está puesta a ojo. La separación entre centros se calcula igual que se
/// calculó la del crash: a 0.55 m y ±28° quedan 0.266 m entre adyacentes, sobre los 0.260 que
/// exige el radio del pad más la holgura mínima.
///
/// La primera versión del diseño ponía ±26° a 0.45 m, que da 0.202 m: los tres pads se
/// solapaban y un golpe en la zona común habría disparado dos acciones.
///
/// EL PAD DEL MENÚ MIDE 0.12 m Y EL DEL KIT SIGUE EN 0.15. Cinco opciones no caben a ±35° sin
/// repetir el problema de arriba. El del kit es intocable: `PadVisual` lo sincroniza con
/// `ArmDistance`, cambiarlo movería el plano armado y obligaría a remedir la latencia -la medida
/// de éxito 4, la única ganada con margen- y encoger el blanco contaminaría la precisión de la
/// medida 9. El del menú no mide nada: un botón no se cronometra ni se puntúa. Y de paso el menú
/// se distingue del kit de un vistazo, que es lo contrario del defecto que ya ocurrió una vez:
/// tres piezas del kit con la palabra SALIR escrita encima.
public static class ConstruirMenu
{
    const float Radio = 0.55f;
    const float Altura = 0.95f;
    const float Separacion = 28f;

    /// Radio útil del pad de menú. NO es el del kit: ver la nota de arriba.
    const float RadioDelPad = 0.12f;

    /// Las cinco plazas, de izquierda a derecha. EL ORDEN ES EL DE `OpcionesDeMenu`: lo que dice
    /// cada plaza en cada estado lo decide esa tabla, y aquí solo se construye la geometría. Si
    /// los dos órdenes discreparan, las etiquetas saldrían en los pads de al lado.
    static readonly (string etiqueta, EstadoApp.Evento accion, float grados)[] Opciones =
    {
        ("TUTORIAL", EstadoApp.Evento.PedirTutorial, -2f * Separacion),
        ("INFO",     EstadoApp.Evento.PedirInfo,     -Separacion),
        ("TOCAR",    EstadoApp.Evento.PedirTocar,     0f),
        ("LIBRE",    EstadoApp.Evento.PedirLibre,     Separacion),
        ("SALIR",    EstadoApp.Evento.PedirSalir,     2f * Separacion),
    };

    /// El pad que saca del modo libre.
    ///
    /// SE LLAMA MENÚ Y NO SALIR. Dos pads con la misma palabra y distinto efecto -uno cierra la
    /// aplicación, el otro vuelve al menú- es el defecto que este proyecto ya pagó: «le di a
    /// salir y me salió el de tocar». La pantalla de resultados ya resolvió esto llamándolo
    /// MENÚ, y esa palabra se reusa.
    ///
    /// ESTÁ PASADO EL TOMBAJO, FUERA DEL ARCO DE GOLPEO: a +105° no se puede pulsar por accidente
    /// en pleno redoble, que es lo único que de verdad importa en una salida. Queda a 0.375 m del
    /// TomBajo, sobre los 0.320 que exige el radio del pad del kit. A +100° la holgura baja a
    /// 2 mm; a +112° el pad queda más atrás de lo necesario sin ganar nada.
    ///
    /// La elevación desde los ojos a 1.55 m es −41.4°, la misma que el crash, así que entra en el
    /// campo de visión al girar la cabeza.
    const float GradosDelLibre = 105f;
    const float RadioDelLibre = 0.60f;
    const float AlturaDelLibre = 1.02f;

    /// Le da cuerpo visible y rótulo a un pad de menú.
    ///
    /// SIN ESTO EL MENU ERA INVISIBLE. Un DrumPad es solo lógica: el radio, la normal y el
    /// plano armado. Los pads del kit reciben su geometría de PadVisual; estos no tenían
    /// ninguna, así que el menú se encendía correctamente —el log lo confirmó con
    /// «[FlujoApp] -> Menu»— y no había nada que ver.
    static void DarleForma(GameObject pad, string etiqueta)
    {
        // El disco y el radio útil del DrumPad son el MISMO número. Si el disco fuera más grande
        // que el radio, habría borde visible que no registra golpes: se golpea donde se ve.
        const float Radio = RadioDelPad;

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

    /// Un pad de menú entero: geometría, sonido, acción y rótulo.
    static GameObject UnPad(Transform padre, string etiqueta, EstadoApp.Evento accion,
                            float grados, float radio, float altura, DrumKitPiece clic)
    {
        var go = new GameObject($"Pad{etiqueta.Replace(" ", "")}");
        go.transform.SetParent(padre, false);

        float a = grados * Mathf.Deg2Rad;
        go.transform.position = new Vector3(Mathf.Sin(a) * radio, altura, Mathf.Cos(a) * radio);

        var pad = go.AddComponent<DrumPad>();
        var sp0 = new SerializedObject(pad);
        sp0.FindProperty("pieza").objectReferenceValue = clic;

        // EL RADIO ÚTIL, NO SOLO EL DISCO. Dejarlo en el 0.15 por omisión con cinco pads a ±28°
        // haría que KitLayoutTests los declarase solapados -y tendría razón: 0.266 m de cuerda
        // con 0.320 m exigidos-, pero sobre todo un golpe entre dos pads dispararía los dos.
        sp0.FindProperty("radius").floatValue = RadioDelPad;
        sp0.ApplyModifiedProperties();

        var opcion = go.AddComponent<PadDeMenu>();
        var so = new SerializedObject(opcion);
        so.FindProperty("accion").enumValueIndex = (int)accion;
        so.FindProperty("etiqueta").stringValue = etiqueta;
        so.ApplyModifiedProperties();

        DarleForma(go, etiqueta);
        return go;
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
            var hecho = UnPad(raiz.transform, etiqueta, accion, grados, Radio, Altura, clic);
            creados.Add(hecho.GetComponent<DrumPad>());
            opciones.Add(hecho.GetComponent<PadDeMenu>());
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

        // --- El pad MENÚ del modo libre, COLGADO DE LA RAÍZ DEL KIT --------------------
        //
        // Es la decisión menos obvia de todo esto y la que más protege. KitLayoutTests agrupa los
        // pads por `transform.root` y compara solo dentro de cada grupo, porque hasta ahora el
        // menú y el kit nunca estaban encendidos a la vez. El modo libre rompe esa premisa: es el
        // primer estado donde un PadDeMenu coexiste con el kit.
        //
        // Colgándolo del kit, la prueba que YA EXISTE lo compara contra las siete piezas sin
        // tocarla. Colgándolo del menú, se quedaría sin comprobar y el solape saldría en el
        // visor.
        GameObject padLibre = null;
        if (raizKit != null)
        {
            // Se borra el anterior: el menú se reconstruye destruyendo su raíz, pero este pad no
            // vive ahí, así que sin esto cada pasada dejaría un MENÚ más encima del anterior.
            foreach (var viejo in raizKit.GetComponentsInChildren<PadDeMenu>(true))
                Object.DestroyImmediate(viejo.gameObject);

            padLibre = UnPad(raizKit.transform, "MENÚ", EstadoApp.Evento.PedirMenu,
                             GradosDelLibre, RadioDelLibre, AlturaDelLibre, clic);
            padLibre.name = "PadMENU_Libre";
            creados.Add(padLibre.GetComponent<DrumPad>());

            // Apagado en la escena guardada: solo el modo libre lo enciende. Encendido, saldría
            // en el tutorial y en la canción, a la derecha, ofreciendo salir a mitad de pista.
            padLibre.SetActive(false);
        }

        // --- La pantalla de información -----------------------------------------------
        //
        // ES LA OBLIGACIÓN DE LA LICENCIA. El entorno trae tres modelos CC BY, el kit es
        // CC BY-SA 3.0 y la música CC BY 4.0: las tres exigen atribución al distribuir, y meter
        // los archivos en un APK es distribuirlos.
        var panelInfo = host.GetComponent<PanelInfo>() ?? host.AddComponent<PanelInfo>();
        var atribuciones = AssetDatabase.FindAssets("ATRIBUCION", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith("ATRIBUCION.txt"))
            .OrderBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
            .Where(t => t != null)
            .ToArray();

        var spi = new SerializedObject(panelInfo);
        var arrAtr = spi.FindProperty("atribuciones");
        arrAtr.arraySize = atribuciones.Length;
        for (int i = 0; i < atribuciones.Length; i++)
            arrAtr.GetArrayElementAtIndex(i).objectReferenceValue = atribuciones[i];
        if (raizKit != null)
            spi.FindProperty("ancla").objectReferenceValue = raizKit.transform;
        spi.ApplyModifiedProperties();

        var sf2 = new SerializedObject(flujo);
        sf2.FindProperty("kit").objectReferenceValue = raizKit;
        sf2.FindProperty("menu").objectReferenceValue = raiz;
        sf2.FindProperty("tutorial").objectReferenceValue = tutorial;
        sf2.FindProperty("menuPads").objectReferenceValue = menuPads;
        sf2.FindProperty("spawner").objectReferenceValue = spawner;
        sf2.FindProperty("marcador").objectReferenceValue = marcador;
        sf2.FindProperty("panel").objectReferenceValue = panel;
        sf2.FindProperty("panelInfo").objectReferenceValue = panelInfo;

        // EL CATALOGO, SI EXISTE. Lo crea 'Importar pistas de practica'; sin el, TOCAR sigue
        // funcionando con la pista de reserva que el spawner lleva en el inspector, que es como
        // funcionaba antes de que hubiera selector.
        var catalogo = AssetDatabase.FindAssets("t:Catalogo")
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<Catalogo>)
            .FirstOrDefault(c => c != null);
        sf2.FindProperty("catalogo").objectReferenceValue = catalogo;

        // --- Quien arma el kit de cada cancion -----------------------------------------
        //
        // SE MONTA AQUI Y CON LOS PADS YA PUESTOS. El barrido de ConstruirKit rellena todo campo
        // DrumPad[] llamado 'pads', asi que una reconstruccion del kit lo mantiene al dia; pero
        // ese barrido solo ve componentes que YA EXISTEN. Montarlo sin pads y esperar a que
        // alguien reconstruya el kit dejaria la cancion saliendo con las siete piezas puestas
        // hasta entonces, sin que nada lo dijera.
        var porCancion = host.GetComponent<KitPorCancion>() ?? host.AddComponent<KitPorCancion>();
        var spc = new SerializedObject(porCancion);
        var arrPads = spc.FindProperty("pads");
        arrPads.arraySize = kitPads.Length;
        for (int i = 0; i < kitPads.Length; i++)
            arrPads.GetArrayElementAtIndex(i).objectReferenceValue = kitPads[i];
        spc.ApplyModifiedProperties();

        sf2.FindProperty("kitPorCancion").objectReferenceValue = porCancion;

        // El rotulo y el destello que ya monto 'Montar tutorial'. Se REUSAN para avisar de donde
        // esta la salida del modo libre: es el sitio donde el jugador ya aprendio a leer durante
        // el tutorial, y el destello es la senal de "aqui" que ya conoce de los pasos 1 y 2.
        var rotulo = raices.SelectMany(g => g.GetComponentsInChildren<RotuloTutorial>(true))
                           .FirstOrDefault();
        var destello = raices.SelectMany(g => g.GetComponentsInChildren<DestelloPad>(true))
                             .FirstOrDefault();
        sf2.FindProperty("rotulo").objectReferenceValue = rotulo;
        sf2.FindProperty("destello").objectReferenceValue = destello;
        sf2.FindProperty("padLibre").objectReferenceValue = padLibre;

        // La fila, EN EL MISMO ORDEN QUE Opciones, que es el de OpcionesDeMenu. Un orden distinto
        // pondria las etiquetas en los pads de al lado y cada pad haria lo de su vecino.
        var arrFila = sf2.FindProperty("fila");
        arrFila.arraySize = opciones.Count;
        for (int i = 0; i < opciones.Count; i++)
            arrFila.GetArrayElementAtIndex(i).objectReferenceValue = opciones[i];

        // El lector de golpes, el mismo que usa el tutorial en su paso 4. Aqui se enciende en el
        // modo libre y se apaga en el menu: en el menu solo diria que boton se pulso.
        var lector = raices.SelectMany(g => g.GetComponentsInChildren<HitReadout>(true))
                           .FirstOrDefault();
        sf2.FindProperty("lector").objectReferenceValue =
            lector != null ? lector.gameObject : null;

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
        if (sep < 2f * RadioDelPad + 0.02f)
            Debug.LogError($"[ConstruirMenu] Los pads del menu quedan a {sep:F3} m y hacen falta " +
                           $"{2f * RadioDelPad + 0.02f:F3} m: un golpe entre dos disparara los " +
                           "dos.");
        var faltan = new System.Collections.Generic.List<string>();
        if (raizKit == null) faltan.Add("el kit");
        if (spawner == null) faltan.Add("el spawner");
        if (marcador == null) faltan.Add("el marcador");
        if (tutorial == null) faltan.Add("el tutorial");

        string msg =
            $"Menú construido:\n\n" +
            $"  {Opciones.Length} pads a {Radio:F2} m, de {-2f * Separacion:F0}° a " +
            $"{2f * Separacion:F0}°\n" +
            $"  radio del pad: {RadioDelPad:F2} m (el del kit NO se toca)\n" +
            $"  separación entre adyacentes: {sep:F3} m, exigidos " +
            $"{2f * RadioDelPad + 0.02f:F3} m\n" +
            (padLibre != null
                ? $"  pad MENÚ del modo libre a {GradosDelLibre:F0}°, bajo la raíz del kit\n"
                : "  SIN pad de modo libre: no encontré el kit\n") +
            $"  pantalla de información con {atribuciones.Length} archivo(s) de atribución\n" +
            (catalogo != null
                ? $"  catálogo con {catalogo.Cuantas} pista(s) en el selector\n"
                : "  SIN catálogo: TOCAR usará la pista de reserva del spawner\n") +
            $"  kit por canción con {kitPads.Length} pads\n" +
            (rotulo != null && destello != null
                ? "  aviso de la salida del modo libre conectado\n"
                : "  AVISO: sin rótulo o sin destello, el modo libre no señala su salida\n") +
            (lector == null ? "  AVISO: no hay HitReadout; el modo libre no dirá qué suena\n" : "") +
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
