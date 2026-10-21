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

        // El marcador recibe SU PROPIO texto.
        //
        // La primera versión reutilizaba el del indicador de golpes «para no tapar la vista con
        // dos paneles», y el resultado fue que HitReadout y Scoreboard escribían sobre el mismo
        // TMP_Text y se pisaban. Dos cosas que quieren decir algo distinto necesitan dos sitios.
        var kit = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Kit");
        var texto = TextoDelMarcador(marcador, kit != null ? kit.transform : null);
        var soMarc = new SerializedObject(marcador);
        soMarc.FindProperty("spawner").objectReferenceValue = spawner;
        soMarc.FindProperty("reloj").objectReferenceValue = reloj;
        soMarc.FindProperty("texto").objectReferenceValue = texto;

        // El veredicto de cada golpe va sobre el pad golpeado, no en el panel: leer un marcador
        // colocado arriba obliga a dejar de ver los pads, y en VR eso es dejar de ver lo que
        // estás tocando.
        var popup = Buscar<JudgePopup>();
        if (popup == null)
        {
            popup = marcador.gameObject.AddComponent<JudgePopup>();
            hechos.Add("JudgePopup añadido: el veredicto aparece sobre el pad golpeado");
        }
        soMarc.FindProperty("globos").objectReferenceValue = popup;

        // El aro de cada pad: la cuenta atrás sobre el blanco y el veredicto en el borde.
        //
        // Los pads se copian DE LOS DEL SPAWNER, que es la lista que ConstruirKit mantiene al
        // día. Volver a buscarlos aquí abriría una segunda fuente de verdad, que es justo el
        // defecto que dejó al bombo sin pad: dos listas del mismo kit se desincronizan.
        var aros = Buscar<AroDeNota>();
        if (aros == null)
        {
            aros = marcador.gameObject.AddComponent<AroDeNota>();
            hechos.Add("AroDeNota añadido: cuenta atrás y veredicto en el borde del pad");
        }
        var soAros = new SerializedObject(aros);
        soAros.FindProperty("spawner").objectReferenceValue = spawner;
        var padsSpawner = new SerializedObject(spawner).FindProperty("pads");
        var padsAros = soAros.FindProperty("pads");
        padsAros.arraySize = padsSpawner.arraySize;
        for (int i = 0; i < padsSpawner.arraySize; i++)
            padsAros.GetArrayElementAtIndex(i).objectReferenceValue =
                padsSpawner.GetArrayElementAtIndex(i).objectReferenceValue;
        // EL AFINADO SE ESCRIBE, NO SE HEREDA DEL VALOR POR DEFECTO.
        //
        // Aquí se perdió una sesión con el visor puesto. El aro se rediseñó para cerrarse
        // hacia dentro en 0.60 s, pero el componente ya estaba serializado en la escena con
        // los números de la versión anterior —2.6 radios hacia fuera y anticipación 0—, y
        // cambiar el valor por defecto en C# NO toca un componente ya serializado. En el visor
        // el aro recorría sus doce centímetros en cincuenta milisegundos.
        //
        // Es el mismo defecto que ya costó los tamaños de texto. La única forma de garantizar
        // un valor afinado es escribirlo desde aquí y comprobarlo con una prueba de escena.
        Afinar(soAros, "radioInicial",         AroDeNota.Afinado.RadioInicial);
        Afinar(soAros, "radioFinal",           AroDeNota.Afinado.RadioFinal);
        Afinar(soAros, "radioVeredicto",       AroDeNota.Afinado.RadioVeredicto);
        Afinar(soAros, "anticipacionSegundos", AroDeNota.Afinado.Anticipacion);
        Afinar(soAros, "alfaInicial",          AroDeNota.Afinado.AlfaInicial);
        Afinar(soAros, "alfaFinal",            AroDeNota.Afinado.AlfaFinal);
        Afinar(soAros, "duracionVeredicto",    AroDeNota.Afinado.DuracionVeredicto);
        Afinar(soAros, "duracionMiss",         AroDeNota.Afinado.DuracionMiss);
        Afinar(soAros, "picoPerfect",          AroDeNota.Afinado.PicoPerfect);
        Afinar(soAros, "picoGood",             AroDeNota.Afinado.PicoGood);
        Afinar(soAros, "picoMiss",             AroDeNota.Afinado.PicoMiss);
        Afinar(soAros, "grosor",               AroDeNota.Afinado.Grosor);
        AfinarEntero(soAros, "capasPorPad",    AroDeNota.Afinado.Capas);

        soAros.ApplyModifiedPropertiesWithoutUndo();
        hechos.Add($"aros: spawner, {padsAros.arraySize} pads y el afinado " +
                   $"({AroDeNota.Afinado.RadioInicial:F2} -> " +
                   $"{AroDeNota.Afinado.RadioFinal:F2} radios en " +
                   $"{AroDeNota.Afinado.Anticipacion:F2} s)");

        // El aviso periférico: el borde de la visión se ilumina del lado de una pieza que
        // queda fuera del campo de visión. La cámara se deja VACÍA a propósito: en el editor
        // el rig de XR no tiene todavía la cámara que usará el visor, y el componente toma
        // Camera.main en su Awake, que es la que de verdad mira.
        var aviso = Buscar<AvisoPeriferico>();
        if (aviso == null)
        {
            aviso = marcador.gameObject.AddComponent<AvisoPeriferico>();
            hechos.Add("AvisoPeriferico añadido: el borde avisa de las piezas fuera de vista");
        }
        var soAviso = new SerializedObject(aviso);
        soAviso.FindProperty("spawner").objectReferenceValue = spawner;
        var padsAviso = soAviso.FindProperty("pads");
        padsAviso.arraySize = padsSpawner.arraySize;
        for (int i = 0; i < padsSpawner.arraySize; i++)
            padsAviso.GetArrayElementAtIndex(i).objectReferenceValue =
                padsSpawner.GetArrayElementAtIndex(i).objectReferenceValue;
        // El afinado del aviso se escribe por el mismo motivo que el del aro. Hoy los valores
        // de la escena ya coinciden, porque el componente se creó con ellos; escribirlos es lo
        // que impide que el próximo cambio de un valor por defecto se quede sin llegar.
        Afinar(soAviso, "gradosEnciende",       AvisoPeriferico.Afinado.GradosEnciende);
        Afinar(soAviso, "gradosApaga",          AvisoPeriferico.Afinado.GradosApaga);
        Afinar(soAviso, "anticipacionSegundos", AvisoPeriferico.Afinado.Anticipacion);
        Afinar(soAviso, "alfaMaximo",           AvisoPeriferico.Afinado.AlfaMaximo);
        Afinar(soAviso, "subidaSegundos",       AvisoPeriferico.Afinado.Subida);
        Afinar(soAviso, "bajadaSegundos",       AvisoPeriferico.Afinado.Bajada);
        Afinar(soAviso, "minimoEncendido",      AvisoPeriferico.Afinado.MinimoEncendido);
        Afinar(soAviso, "esperaEntreLados",     AvisoPeriferico.Afinado.EsperaEntreLados);

        soAviso.ApplyModifiedPropertiesWithoutUndo();
        hechos.Add($"aviso periférico: spawner, {padsAviso.arraySize} pads y el afinado " +
                   $"({AvisoPeriferico.Afinado.GradosEnciende:F0}/" +
                   $"{AvisoPeriferico.Afinado.GradosApaga:F0} grados, alfa " +
                   $"{AvisoPeriferico.Afinado.AlfaMaximo:F2})");

        soMarc.FindProperty("aros").objectReferenceValue = aros;
        soMarc.ApplyModifiedPropertiesWithoutUndo();
        hechos.Add($"marcador: spawner, reloj, texto propio ({texto.name}), globos");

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

        
    /// Escribe un valor afinado en el componente serializado, avisando si estaba en otro.
    ///
    /// El aviso importa más que la escritura: significa que alguien cambió el número en el
    /// inspector, o que el componente venía de una versión anterior del código.
    static void Afinar(SerializedObject so, string campo, float valor)
    {
        var p = so.FindProperty(campo);
        if (p == null)
        {
            Debug.LogWarning($"[CablearJuegoDeRitmo] el campo '{campo}' ya no existe en el " +
                             "componente. Si se renombró, hay que renombrarlo también aquí.");
            return;
        }
        if (!Mathf.Approximately(p.floatValue, valor))
            Debug.Log($"[CablearJuegoDeRitmo] {campo}: {p.floatValue} -> {valor}");
        p.floatValue = valor;
    }

    /// Igual que Afinar, para un entero.
    static void AfinarEntero(SerializedObject so, string campo, int valor)
    {
        var p = so.FindProperty(campo);
        if (p == null)
        {
            Debug.LogWarning($"[CablearJuegoDeRitmo] el campo '{campo}' ya no existe en el " +
                             "componente. Si se renombró, hay que renombrarlo también aquí.");
            return;
        }
        if (p.intValue != valor)
            Debug.Log($"[CablearJuegoDeRitmo] {campo}: {p.intValue} -> {valor}");
        p.intValue = valor;
    }

    /// Crea el panel del marcador a la altura del kit, o devuelve el que ya exista.
    ///
    /// Se ancla al KIT y en coordenadas de MUNDO, no al objeto del marcador.
    ///
    /// La primera versión lo colgaba del Scoreboard con posición local, y el objeto del juego
    /// estaba en (1.87, 0, 15.98) porque se creó donde cayó: el panel habría aparecido sobre el
    /// kit… a dieciséis metros. Una posición local solo vale si controlas dónde está el padre.
    ///
    /// La altura 1.15 sale de la geometría: los pads van de y 0.75 a 1.00, así que el jugador
    /// mira hacia abajo. Un panel a la altura de los ojos queda a unos treinta grados de esa
    /// mirada y obliga a levantar la cabeza; a esta altura cae en visión periférica.
    static TMP_Text TextoDelMarcador(Scoreboard marcador, Transform kit)
    {
        const string Nombre = "PanelMarcador";

        var previo = marcador.transform.Find(Nombre);
        if (previo != null)
        {
            var t0 = previo.GetComponent<TMP_Text>();
            if (t0 != null)
            {
                t0.transform.position = AnclaDelPanel(kit);
                return t0;
            }
        }

        var go = new GameObject(Nombre);
        go.transform.SetParent(marcador.transform, true);   // conserva la posición de mundo
        go.transform.position = AnclaDelPanel(kit);

        var t = go.AddComponent<TextMeshPro>();
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        // TMP 3D mide en METROS. Se deja autoajuste porque el texto de prueba engaña sobre el
        // tamaño real: una línea que cabe vacía se sale llena.
        t.enableAutoSizing = true;
        t.fontSizeMin = 0.5f;
        t.fontSizeMax = 2.0f;
        t.rectTransform.sizeDelta = new Vector2(0.85f, 0.26f);
        t.text = "Perfect 0   Good 0   Miss 0";

        return t;
    }

    /// Punto de mundo donde va el panel: sobre los pads, un poco más allá.
    ///
    /// Se calcula de la posición MEDIA DE LOS PADS, no del objeto Kit. Al subir la batería
    /// encima del escenario, el panel se quedó abajo porque estaba anclado al objeto raíz y
    /// los pads se habían movido por su cuenta. Siguiendo a los pads, el panel va a donde de
    /// verdad se está tocando, sin depender de qué objeto se haya movido.
    static Vector3 AnclaDelPanel(Transform kit)
    {
        // LOS BOTONES DEL MENU NO CUENTAN. Llevan DrumPad para poder golpearse, pero estan
        // donde se lee un menu, no donde se toca: metidos en el promedio corrian el panel de
        // sitio, y desde que el rotulo del tutorial se ancla a este panel, correrlo mueve dos
        // cosas en vez de una.
        var pads = UnityEngine.SceneManagement.SceneManager.GetActiveScene()
            .GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<DrumPad>(true))
            .Where(p => p.GetComponent<PadDeMenu>() == null)
            .ToArray();

        if (pads.Length > 0)
        {
            Vector3 centro = Vector3.zero;
            float alto = float.NegativeInfinity;
            foreach (var p in pads)
            {
                centro += p.Center;
                alto = Mathf.Max(alto, p.Center.y);
            }
            centro /= pads.Length;
            // Por encima del pad MÁS ALTO, no del promedio: si no, el panel se cruza con los
            // platillos, que están 25 cm más arriba que los toms.
            return new Vector3(centro.x, alto + 0.40f, centro.z + 0.45f);
        }

        Vector3 origen = kit != null ? kit.position : Vector3.zero;
        return origen + new Vector3(0f, 1.15f, 0.70f);
    }
}
