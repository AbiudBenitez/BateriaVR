using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Monta el tutorial en la escena y le conecta lo que necesita.
///
/// Se hace por menú porque son cuatro referencias que es fácil olvidar, y una de ellas —el
/// fanout del demostrador— falla en silencio si falta: las demostraciones no sonarían y nadie
/// sabría por qué. Es la misma forma del defecto del array Targets vacío.
public static class CablearTutorial
{
    [MenuItem("Batería/Montar tutorial")]
    public static void Montar()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var raices = escena.GetRootGameObjects();

        // SOLO LOS PADS DEL KIT. Recoger todos los de la escena metia tambien los tres del
        // menu, y eso rompia dos cosas: el paso de recorrer el kit pediria diez piezas
        // mientras el flujo tiene el menu apagado durante el tutorial -imposible de
        // completar-, y al reconstruir el menu esas tres referencias quedaban en cero y
        // reventaban el arranque con una excepcion que nadie podia ver.
        var pads = raices.SelectMany(g => g.GetComponentsInChildren<DrumPad>(true))
                         .Where(p => p.GetComponent<PadDeMenu>() == null)
                         .ToArray();
        var fanout = raices.SelectMany(g => g.GetComponentsInChildren<DrumHitFanout>(true))
                           .FirstOrDefault();

        if (pads.Length == 0 || fanout == null)
        {
            EditorUtility.DisplayDialog("Batería",
                "Falta el kit o el fanout en la escena. Abre la escena del kit antes de " +
                "montar el tutorial.", "Vale");
            return;
        }

        var host = raices.FirstOrDefault(g => g.name == "Tutorial") ?? new GameObject("Tutorial");

        var demo = host.GetComponent<Demostrador>() ?? host.AddComponent<Demostrador>();
        var so = new SerializedObject(demo);
        so.FindProperty("fanout").objectReferenceValue = fanout;
        so.ApplyModifiedProperties();

        var runner = host.GetComponent<TutorialRunner>() ?? host.AddComponent<TutorialRunner>();
        var sr = new SerializedObject(runner);
        sr.FindProperty("demostrador").objectReferenceValue = demo;
        var arr = sr.FindProperty("pads");
        arr.arraySize = pads.Length;
        for (int i = 0; i < pads.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = pads[i];

        // El bombo es el pad mas grande y el mas facil de acertar sin practica.
        var ensayo = pads.FirstOrDefault(p => p.NombrePieza.ToLower().Contains("bombo")) ?? pads[0];
        sr.FindProperty("padDeEnsayo").objectReferenceValue = ensayo;
        sr.ApplyModifiedProperties();

        // El destello: sin el, un golpe no produce ninguna senal visual y la demostracion es
        // imposible de ubicar. Se oye un golpe y no hay forma de saber en que pieza.
        var destello = host.GetComponent<DestelloPad>() ?? host.AddComponent<DestelloPad>();

        // La baqueta fantasma y el rotulo. Sin la baqueta el tutorial ensena DONDE golpear
        // pero no QUE hacer, que es lo que la primera corrida real dejo claro: el paso del
        // pulso costo tres intentos y treinta segundos sin lograrse.
        var fantasma = host.GetComponent<BaquetaFantasma>() ?? host.AddComponent<BaquetaFantasma>();
        var rotulo = host.GetComponent<RotuloTutorial>() ?? host.AddComponent<RotuloTutorial>();

        // EL ROTULO VA DONDE ESTA EL MARCADOR.
        //
        // Durante el tutorial el marcador esta apagado -no se puntua nada- y ese hueco es el
        // sitio que el jugador ya tiene aprendido para leer. Antes el rotulo colgaba del bombo,
        // que esta descentrado a la derecha: quedaba a 31 cm del eje y 45 cm mas cerca, o sea
        // fuera del frente.
        //
        // Se ancla al panel en vez de copiarle la posicion: si el panel se mueve, el rotulo lo
        // sigue sin que nadie tenga que acordarse de esto. Colocar() lee ancla.position, que
        // sigue siendo valida con el panel desactivado, que es justo como estara.
        var scoreboard = raices.SelectMany(g => g.GetComponentsInChildren<Scoreboard>(true))
                               .FirstOrDefault();
        var panelMarcador = scoreboard != null
            ? new SerializedObject(scoreboard).FindProperty("texto").objectReferenceValue as Component
            : null;

        var srot = new SerializedObject(rotulo);
        srot.FindProperty("ancla").objectReferenceValue =
            panelMarcador != null ? panelMarcador.transform : ensayo.transform;
        // Con el panel por ancla la altura es cero: su posicion YA es la buena. El 0.55 solo
        // aplica al repliegue sobre el pad de ensayo.
        srot.FindProperty("altura").floatValue = panelMarcador != null ? 0f : 0.55f;
        // EL TAMANO SE ESCRIBE AQUI, no se deja al valor por defecto de la clase.
        //
        // Cambiar un default en C# NO cambia los componentes ya serializados: la escena
        // conserva el valor de cuando el componente se anadio. Tres correcciones seguidas del
        // tamano del rotulo -0.045 a 0.30 a 0.60- no llegaron nunca a la escena, que seguia
        // en 0.045, y se pidieron tres pruebas en el visor de cambios que no existian.
        //
        // Sube de 0.50 a 0.85 porque el rotulo pasa de 0.50 m de los ojos a 0.87: 1.7 veces mas
        // lejos, y a igual cuerpo el que esta lejos se ve menor. El 0.50 es el unico valor
        // validado en el visor, asi que se escala desde ahi y no desde el default de la clase.
        srot.FindProperty("tamano").floatValue = 0.85f;
        srot.ApplyModifiedProperties();

        // Los veredictos, al tamano del Indicador de pad, que se valido como comodo de leer.
        // Estaban serializados en 0.05, que con el factor 36 de TMP da 1.8 de cuerpo: nueve
        // veces el Indicador.
        foreach (var jp in raices.SelectMany(g => g.GetComponentsInChildren<JudgePopup>(true)))
        {
            var sj = new SerializedObject(jp);
            sj.FindProperty("tamano").floatValue = 0.00556f;   // 0.00556 x 36 = 0.200
            sj.ApplyModifiedProperties();
        }

        sr.FindProperty("destello").objectReferenceValue = destello;
        sr.FindProperty("fantasma").objectReferenceValue = fantasma;
        sr.FindProperty("rotulo").objectReferenceValue = rotulo;

        // EL LECTOR DE GOLPES, PARA EL PASO DE LAS INTENSIDADES. Es el HitReadout que ya existe
        // -el del 21-sep, que dice que pieza se registro y con que potencia-, no uno nuevo: ese
        // texto es justo la prueba de que el sistema distingue los tres niveles, y construir un
        // segundo seria tener dos cosas que dicen lo mismo y pueden discrepar.
        //
        // Se guarda el OBJETO y no el componente: lo que hace el tutorial es encenderlo y
        // apagarlo, y un componente desactivado seguiria dibujando su texto.
        var lector = Object.FindAnyObjectByType<HitReadout>(FindObjectsInactive.Include);
        string notaLector = lector != null
            ? "lector de golpes conectado (se enciende solo en el paso 4)"
            : "AVISO: no hay HitReadout en la escena; el paso 4 no podra ensenar la potencia";
        sr.FindProperty("lector").objectReferenceValue =
            lector != null ? lector.gameObject : null;

        sr.ApplyModifiedProperties();

        // ARRANQUE TUTORIAL YA NO SE MONTA. FlujoApp decide si el tutorial se ve, consultando
        // la misma marca en disco. Tenerlo aqui era una trampa de ORDEN: montar el tutorial
        // despues de construir el menu lo devolvia a la escena, y con el vuelve el defecto de
        // los dos arranques compitiendo que dejo el flujo colgado.

        var sd = new SerializedObject(destello);
        var arrD = sd.FindProperty("pads");
        arrD.arraySize = pads.Length;
        for (int i = 0; i < pads.Length; i++)
            arrD.GetArrayElementAtIndex(i).objectReferenceValue = pads[i];
        sd.ApplyModifiedProperties();

        // El runner y el destello tienen que recibir los golpes: van al array Targets del
        // fanout.
        var sf = new SerializedObject(fanout);
        var targets = sf.FindProperty("targets");
        foreach (Object destino in new Object[] { runner, destello })
        {
            bool ya = Enumerable.Range(0, targets.arraySize)
                .Any(i => targets.GetArrayElementAtIndex(i).objectReferenceValue == destino);
            if (ya) continue;
            targets.arraySize++;
            targets.GetArrayElementAtIndex(targets.arraySize - 1).objectReferenceValue = destino;
        }
        sf.ApplyModifiedProperties();

        // El juego tiene que esperar al tutorial. Sin esto el tutorial es invisible: arranca
        // a la vez que la cancion y sus demostraciones se mezclan con las notas que ya caen.
        var arranqueJuego = raices.SelectMany(g => g.GetComponentsInChildren<ArranqueDePrueba>(true))
                                  .FirstOrDefault();
        string notaArranque;
        if (arranqueJuego != null)
        {
            var sap = new SerializedObject(arranqueJuego);
            sap.FindProperty("esperarSenal").boolValue = true;
            sap.ApplyModifiedProperties();
            sr.FindProperty("juego").objectReferenceValue = arranqueJuego;
            sr.ApplyModifiedProperties();
            notaArranque = "el juego espera al tutorial";
        }
        else
        {
            notaArranque = "AVISO: no hay ArranqueDePrueba; el juego podria arrancar a la vez " +
                           "que el tutorial y hacerlo invisible";
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Selection.activeGameObject = host;

        EditorUtility.DisplayDialog("Batería",
            $"Tutorial montado:\n\n  {pads.Length} pads conectados\n  " +
            $"pad de ensayo: {ensayo.NombrePieza}\n  runner anadido al fanout\n  " +
            $"{notaArranque}\n  destello, baqueta fantasma y rotulo conectados\n  " +
            $"{notaLector}\n  " +
            $"disco de medicion apagado en los pads\n\n" +
            "Para volver a verlo despues de la primera vez, manten el gatillo tres segundos " +
            "al arrancar.", "Vale");
    }

    /// Borra la marca de "ya visto".
    ///
    /// OJO: esto solo afecta al EDITOR. En el visor la marca vive en su propio
    /// persistentDataPath, y se borra desde fuera con `scripts/quest.sh tutorial`. La version
    /// anterior usaba PlayerPrefs y no habia ninguna forma de borrarlos en el visor: una vez
    /// visto el tutorial, quedaba inalcanzable.
    [MenuItem("Batería/Olvidar que el tutorial se vio (solo editor)")]
    public static void Olvidar()
    {
        string ruta = System.IO.Path.Combine(Application.persistentDataPath,
                                             "tutorial_visto.txt");
        if (System.IO.File.Exists(ruta)) System.IO.File.Delete(ruta);
        Debug.Log($"[Tutorial] Marca borrada en el editor ({ruta}). En el visor usa " +
                  "scripts/quest.sh tutorial");
    }
}
