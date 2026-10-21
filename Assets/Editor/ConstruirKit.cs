using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Coloca las seis piezas en arco con alcance graduado.
///
/// La disposición no es estética. El acta mide coordinación óculo-manual y RANGO DE ALCANCE, y
/// un arco de distancia constante no ejercita el rango. Aquí las piezas más tocadas quedan
/// cerca y los acentos lejos, con tres radios distintos: el terapeuta gradúa la dificultad
/// acercando o alejando piezas, que es la ventaja sobre una batería real que declara el §2.5
/// del diseño técnico.
public static class ConstruirKit
{
    const string CarpetaPiezas = "Assets/Audio/Piezas";

    /// Ángulo respecto al frente, radio en metros, altura en metros, nombre del asset.
    ///
    /// LA ALTURA ES LO QUE HACE QUE QUEPAN. La primera versión puso las seis piezas a la misma
    /// altura en un arco de ±65°, y las cinco parejas adyacentes SE SOLAPABAN — Tarola y Bombo
    /// por 8 cm. Un golpe en la zona compartida disparaba los dos pads: dos piezas de un solo
    /// golpe, que rompe justo el criterio de "cada golpe se registra con su pieza".
    ///
    /// Los platillos arriba, como en una batería real, separan en la tercera dimensión lo que
    /// en planta está cerca. Con eso el arco se cierra a ±60°, el alcance baja a 0.40–0.62 m y
    /// los pads quedan MÁS grandes que antes. El radio de 0.15 nunca fue el problema.
    /// LO QUE IMPORTA NO ES LA ALTURA DE CADA PIEZA, SINO EL RECORRIDO VERTICAL DEL CONJUNTO.
    ///
    /// La disposicion anterior abarcaba 43 grados de elevacion: con la mirada en la tarola, el
    /// crash quedaba 37 grados por encima y en la practica no se veia. No era que el crash
    /// estuviera alto, era que el kit estaba demasiado estirado en vertical.
    ///
    /// Esta baja a 18.4 grados y el crash queda a 16 de la tarola: dentro del mismo campo de
    /// vision. El precio es un arco de mas menos 79 grados, con los extremos casi de lado. Se
    /// acepta porque girar la cabeza es natural y levantarla con un visor puesto no lo es.
    ///
    /// NO SE PUDO HACER MAS COMPACTO. Siete pads de 30 cm de diametro en 70 cm de alcance no
    /// caben sin usar la altura para separarlos: se barrieron angulos, radios y alturas con
    /// pads de 0.15, 0.13 y 0.11 m, y tambien con radios distintos por pieza como en una
    /// bateria real. Con los pads actuales, 18.4 grados es el minimo que existe. Bajarlos a
    /// 0.11 m daria 9.6, pero serian blancos un 46 por ciento mas pequenos en area y eso
    /// contaminaria la precision que mide la medida de exito 9.
    ///
    /// Elevaciones desde los ojos, a 1.55 m:
    ///     Crash -41.5 · HiHat y Platillo -39.2 · TomBajo -52.8
    ///     TomAlto, Tarola y Bombo -57.7
    static readonly (string pieza, float grados, float radio, float altura)[] Disposicion =
    {
        ("Crash",    -79f, 0.60f, 1.02f),
        ("HiHat",    -47f, 0.60f, 1.06f),
        ("TomAlto",  -39f, 0.50f, 0.76f),
        ("Tarola",     0f, 0.50f, 0.76f),   // la mas tocada, al frente
        ("Bombo",     39f, 0.50f, 0.76f),
        ("Platillo",  47f, 0.60f, 1.06f),
        ("TomBajo",   79f, 0.60f, 0.76f),
    };

    /// Holgura mínima exigida entre los BORDES de dos pads. Por debajo de esto un golpe puede
    /// caer dentro de dos a la vez.
    const float HolguraMinima = 0.02f;

    [MenuItem("Batería/Construir kit de 7 piezas")]
    public static void Construir()
    {
        // LA PLANTILLA TIENE QUE SER UN PAD DEL KIT, NO UNO DEL MENU.
        //
        // FindAnyObjectByType devuelve el primero que encuentre, y desde que existe el menu
        // ese puede ser un PadDeMenu. Clonarlo arrastraba su componente y su disco con
        // rotulo: tres piezas del kit acabaron con PadDeMenu en vez de PadVisual, y con la
        // palabra TUTORIAL o SALIR escrita encima del parche.
        //
        // Se exige ademas que tenga PadVisual, que es lo que distingue un pad tocable de un
        // boton: clonar un pad sin geometria daria siete piezas invisibles.
        var plantilla = Object.FindObjectsByType<DrumPad>(FindObjectsInactive.Include,
                                                          FindObjectsSortMode.None)
            .FirstOrDefault(p => p.GetComponent<PadVisual>() != null
                              && p.GetComponent<PadDeMenu>() == null);

        if (plantilla == null)
        {
            EditorUtility.DisplayDialog("Construir kit",
                "No encuentro ningun pad con PadVisual del que clonar los demas. Sin plantilla " +
                "el kit saldria sin parches ni aros: siete colisionadores invisibles que suenan " +
                "al golpearlos pero no se ven.\n\n" +
                "Abre Cap04_Pad y comprueba que quede al menos un pad de bateria entero.",
                "Vale");
            return;
        }
        if (plantilla == null)
        {
            EditorUtility.DisplayDialog("Batería",
                "No encontré ningún DrumPad en la escena.\n\n" +
                "Abre Cap04_Pad.unity: el kit se construye a partir del pad que ya existe.",
                "Vale");
            return;
        }

        var fanout = Object.FindAnyObjectByType<DrumHitFanout>();

        Undo.SetCurrentGroupName("Construir kit de 7 piezas");
        int grupo = Undo.GetCurrentGroup();

        // IDEMPOTENCIA. La primera versión reutilizaba un pad como plantilla y clonaba los
        // otros cinco, así que la segunda ejecución dejaba 11 pads en vez de 6. Ahora se
        // recogen TODOS los existentes y se reutilizan; los que sobren se borran.
        // LOS PADS DEL MENU NO SON PIEZAS DEL KIT Y NO SE REUTILIZAN.
        //
        // Recoger todos y ordenarlos por nombre ponia PadSALIR, PadTOCAR y PadTUTORIAL por
        // delante de Pad_Bombo, asi que las tres primeras piezas del kit eran los botones del
        // menu renombrados: conservaban su PadDeMenu y su disco con rotulo, y el jugador veia
        // la palabra SALIR escrita sobre un platillo.
        //
        // Tambien se incluyen los inactivos: durante el menu el kit esta apagado, y no verlos
        // haria que una reconstruccion creara pads duplicados.
        var noDelMenu = Object.FindObjectsByType<DrumPad>(FindObjectsInactive.Include,
                                                          FindObjectsSortMode.None)
            .Where(p => p.GetComponent<PadDeMenu>() == null)
            .ToList();

        // UN PAD SIN PadVisual NO SE REUTILIZA: SE TIRA Y SE CLONA OTRO.
        //
        // Reutilizar conserva las referencias del pad y el PadVisual ya montado -eso es lo que
        // lo hace valer la pena-, pero daba por hecho que el pad REUTILIZADO tiene PadVisual. Y
        // los que venian de haber sido botones del menu no lo tienen: tienen un hijo Disco con
        // su rotulo. Quitarles el componente PadDeMenu no basta, porque el texto que se ve
        // cuelga del Disco, no del componente. Tres piezas se quedaron sin parche, sin aro y
        // con la palabra TUTORIAL escrita encima.
        //
        // Los sanos van primero para que se reutilicen ellos; los roturos caen en los sobrantes
        // y los borra el mismo bucle que ya limpiaba los duplicados.
        var existentes = noDelMenu.Where(p => p.GetComponent<PadVisual>() != null).ToList();
        existentes.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        var rotos = noDelMenu.Where(p => p.GetComponent<PadVisual>() == null).ToList();

        // Raíz común: permite mover el kit entero sin deshacer la disposición.
        var raiz = GameObject.Find("Kit");
        if (raiz == null)
        {
            raiz = new GameObject("Kit");
            Undo.RegisterCreatedObjectUndo(raiz, "Crear raíz del kit");
        }
        raiz.transform.position = Vector3.zero;
        raiz.transform.rotation = Quaternion.identity;

        string msg_cal = "";
        var pads = new System.Collections.Generic.List<DrumPad>();
        var faltantes = new System.Collections.Generic.List<string>();

        foreach (var (nombre, grados, radio, altura) in Disposicion)
        {
            var pieza = AssetDatabase.LoadAssetAtPath<DrumKitPiece>($"{CarpetaPiezas}/{nombre}.asset");
            if (pieza == null) { faltantes.Add(nombre); continue; }

            // Reutiliza el pad existente para la primera pieza: conserva sus referencias y el
            // PadVisual ya montado.
            DrumPad pad;
            if (pads.Count < existentes.Count)
            {
                pad = existentes[pads.Count];
                Undo.RecordObject(pad.gameObject, "Reubicar pad");
            }
            else
            {
                var go = Object.Instantiate(plantilla.gameObject);

                // Por si la plantilla arrastrara algo que no toca. Barato y evita que un
                // descuido futuro vuelva a meter un boton dentro del kit.
                foreach (var sobra in go.GetComponentsInChildren<PadDeMenu>(true))
                    Object.DestroyImmediate(sobra);
                Undo.RegisterCreatedObjectUndo(go, $"Crear pad {nombre}");
                pad = go.GetComponent<DrumPad>();
            }
            Undo.SetTransformParent(pad.transform, raiz.transform, "Meter pad en el kit");

            pad.gameObject.name = $"Pad_{nombre}";
            float rad = grados * Mathf.Deg2Rad;
            pad.transform.position = new Vector3(Mathf.Sin(rad) * radio, altura, Mathf.Cos(rad) * radio);
            pad.transform.rotation = Quaternion.identity;   // normal hacia arriba

            var so = new SerializedObject(pad);
            so.FindProperty("pieza").objectReferenceValue = pieza;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pad);

            var visual = pad.GetComponent<PadVisual>();
            if (visual != null) visual.Sincronizar();

            pads.Add(pad);
        }

        // TODO el que guarde un DrumPad[] llamado "pads" se recablea aquí, no solo los
        // trackers.
        //
        // POR QUÉ ES UN BARRIDO Y NO UNA LISTA DE COMPONENTES. Esta función movía las piezas
        // de un objeto a otro en cada pasada —el pad que ayer era el crash hoy es el bombo— y
        // solo volvía a cablear el StickTracker. Los demás consumidores conservaban
        // referencias válidas a objetos que ya representaban otra pieza, así que nada aparecía
        // roto: el NoteSpawner se quedó con cuatro pads y sin el bombo, y como resuelve el
        // destino de cada nota por su Pieza, las notas de bombo se quedaron sin pad.
        //
        // El síntoma no se parecía a la causa, otra vez: no "falta un pad", sino "el bombo
        // perdió su guía y ya no me marca cuando lo toco". Tres cuartas partes de las notas de
        // la pista real son bombo o hi-hat, o sea que la canción se quedó casi sin indicador.
        //
        // Una lista de componentes a mano reproduce el defecto en cuanto alguien añada el
        // octavo consumidor. El barrido no se puede olvidar de uno.
        var recableados = RecablearConsumidores(plantilla.gameObject.scene, pads);

        // Los pads que sobran de una ejecución anterior. Sin esto la segunda pasada dejaba 11.
        int sobrantes = 0;
        foreach (var viejo in existentes.Concat(rotos))
            if (!pads.Contains(viejo))
            {
                Undo.DestroyObjectImmediate(viejo.gameObject);
                sobrantes++;
            }

        // Comprobación que faltaba en la primera versión y que costó cinco pares solapados.
        string solapes = Solapes(pads);

        // El calibrador debe mover el KIT, no un pad suelto: si no, el botón A saca una pieza
        // de su sitio y rompe la disposición.
        var cal = Object.FindAnyObjectByType<PadCalibrator>();
        if (cal != null && pads.Count > 0)
        {
            var soCal = new SerializedObject(cal);
            soCal.FindProperty("objetivo").objectReferenceValue = raiz.transform;
            var refPad = pads.FirstOrDefault(x => x.name.Contains("Tarola")) ?? pads[0];
            soCal.FindProperty("pad").objectReferenceValue = refPad;
            soCal.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(cal);
            msg_cal = $"Calibrador: mueve '{raiz.name}' tomando '{refPad.name}' como referencia.";
        }

        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(plantilla.gameObject.scene);

        var msg = new System.Text.StringBuilder();
        msg.AppendLine($"{pads.Count} piezas colocadas en arco:\n");
        foreach (var (nombre, grados, radio, altura) in Disposicion)
            if (!faltantes.Contains(nombre))
                msg.AppendLine($"  {nombre,-9} {grados,4:F0}°  r {radio:F2} m  altura {altura:F2} m");
        msg.AppendLine($"\n{pads.Count} pads cableados en: " +
                       (recableados.Count > 0 ? string.Join(", ", recableados) : "NADIE"));
        if (sobrantes > 0) msg.AppendLine($"{sobrantes} pad(s) sobrantes eliminados.");
        if (!string.IsNullOrEmpty(solapes))
        {
            msg.AppendLine("\nPADS QUE SE SOLAPAN — un golpe dispararía los dos:");
            msg.Append(solapes);
            Debug.LogError("[ConstruirKit] Hay pads solapados:\n" + solapes);
        }
        if (faltantes.Count > 0)
            msg.AppendLine($"\nFALTAN en {CarpetaPiezas}: {string.Join(", ", faltantes)}\n" +
                           "Ejecuta 'Analizar kit' primero.");
        if (!string.IsNullOrEmpty(msg_cal)) msg.AppendLine(msg_cal);
        msg.Append("\nGuarda la escena (Cmd+S).");

        Debug.Log("[ConstruirKit]\n" + msg);
        EditorUtility.DisplayDialog("Batería", msg.ToString(), "Vale");
    }

    /// Rellena con los pads del kit todo campo `DrumPad[] pads` de la escena.
    ///
    /// Se reconoce por el tipo del elemento, no por el nombre del componente: así vale para
    /// los que existen hoy y para los que vengan.
    ///
    /// El StickTracker queda igualmente con los siete y el menú le añade después sus botones,
    /// que es el orden que ya tenía.
    static System.Collections.Generic.List<string> RecablearConsumidores(
        UnityEngine.SceneManagement.Scene escena,
        System.Collections.Generic.List<DrumPad> pads)
    {
        var hechos = new System.Collections.Generic.List<string>();

        foreach (var comp in escena.GetRootGameObjects()
                                   .SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true)))
        {
            if (comp == null) continue;                 // script perdido

            var so = new SerializedObject(comp);
            var arr = so.FindProperty("pads");
            if (arr == null || !arr.isArray) continue;
            if (arr.arrayElementType != "PPtr<$DrumPad>") continue;

            arr.arraySize = pads.Count;
            for (int i = 0; i < pads.Count; i++)
                arr.GetArrayElementAtIndex(i).objectReferenceValue = pads[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(comp);
            hechos.Add(comp.GetType().Name);
        }

        return hechos;
    }

    /// Devuelve los pares cuyos bordes quedan a menos de HolguraMinima, o cadena vacía.
    ///
    /// Se comprueba sobre las posiciones REALES de los pads, no sobre la tabla: si alguien
    /// mueve uno a mano, el siguiente que ejecute esto se entera.
    static string Solapes(System.Collections.Generic.List<DrumPad> pads)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < pads.Count; i++)
            for (int j = i + 1; j < pads.Count; j++)
            {
                float d = Vector3.Distance(pads[i].Center, pads[j].Center);
                float necesita = pads[i].Radius + pads[j].Radius + HolguraMinima;
                if (d < necesita)
                    sb.AppendLine($"  {pads[i].name} / {pads[j].name}: " +
                                  $"{d:F3} m, hacen falta {necesita:F3} m");
            }
        return sb.ToString();
    }
}
