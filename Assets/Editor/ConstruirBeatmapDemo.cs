using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// Genera el beatmap de demostración sobre el metrónomo de 120 BPM exactos.
///
/// Se genera y no se coloca a mano por el mismo motivo que el metrónomo: el BPM es exacto por
/// construcción, así que un desajuste que apareciera en la demostración solo podría venir del
/// código, nunca del dato.
///
/// Una nota por pulso, nunca dos a la vez.
///
/// La primera versión ponía hi-hat en cada pulso MÁS bombo o tarola: a 120 BPM eran cuatro
/// notas por segundo, y en la prueba real casi todo salió Miss. Un demo donde el jugador falla
/// todo no demuestra que el sistema funcione, demuestra que el patrón es injugable.
///
/// Bajar el hi-hat a la mitad no bastaba: seguía cayendo EN EL MISMO PULSO que el bombo, o sea
/// exigiendo las dos manos a la vez, que es más difícil y no menos. Ahora cada pulso lleva una
/// sola nota y las piezas se turnan: dos notas por segundo, una mano cada vez, y aun así se
/// ven tres piezas distintas respondiendo.
public static class ConstruirBeatmapDemo
{
    const string RutaBeatmap = "Assets/Audio/Pruebas/Beatmap_Demo.asset";
    const string RutaPista   = "Assets/Audio/Pruebas/Metronomo_120BPM.wav";
    const int Compases = 16;                 // 32 segundos a 120 BPM

    // --- Beatmap sobre música real -----------------------------------------------------
    //
    // El BPM y el primer pulso están MEDIDOS, no copiados de la descripción del autor. Se
    // midieron con scripts/tempo.py: autocorrelación sobre 23 ventanas de 20 s, desviación de
    // 0.10 BPM, y los ataques caen en esa rejilla con z = 23.6 contra 200 fases al azar.
    //
    // El decimal importa: a 80.00 redondo la rejilla se desvía unos 5 ms cada 100 compases, y
    // eso basta para que el beatmap se despegue de la música hacia el final.
    const string RutaBeatmapReal = "Assets/Audio/Musica/Beatmap_MaccaryBay.asset";
    const string RutaPistaReal   = "Assets/Audio/Musica/Maccary_Bay.wav";
    const double BpmReal         = 79.98;
    const double PrimerPulsoSeg  = 0.008;
    const int ComasesReal        = 32;       // 96 segundos a 79.98 BPM

    [MenuItem("Batería/Construir beatmap sobre música real")]
    public static void ConstruirReal()
    {
        var piezas = Piezas();
        var bombo  = Buscar(piezas, "Bombo");
        var tarola = Buscar(piezas, "Tarola");
        var hihat  = Buscar(piezas, "HiHat", "Hi-Hat");
        if (bombo == null || tarola == null || hihat == null)
        {
            EditorUtility.DisplayDialog("Batería",
                "No encontré las piezas Bombo, Tarola y HiHat. Ejecuta primero " +
                "'Batería → Construir kit de 6 piezas'.", "Vale");
            return;
        }

        var pista = AssetDatabase.LoadAssetAtPath<AudioClip>(RutaPistaReal);
        if (pista == null)
        {
            EditorUtility.DisplayDialog("Batería",
                $"No encontré la pista en {RutaPistaReal}.", "Vale");
            return;
        }

        // El primer pulso no cae en cero, así que las notas se corren ese desfase. Se expresa
        // en beats porque es lo que el beatmap entiende.
        double offsetBeats = PrimerPulsoSeg * BpmReal / 60.0;

        var notas = new List<Beatmap.Nota>();
        for (int c = 0; c < ComasesReal; c++)
        {
            double b = offsetBeats + c * 4.0;
            notas.Add(new Beatmap.Nota { beat = b + 0.0, pieza = bombo  });
            notas.Add(new Beatmap.Nota { beat = b + 1.0, pieza = tarola });
            notas.Add(new Beatmap.Nota { beat = b + 2.0, pieza = hihat  });
            notas.Add(new Beatmap.Nota { beat = b + 3.0, pieza = tarola });
        }

        Guardar(RutaBeatmapReal, pista, BpmReal, 4, notas,
            $"{notas.Count} notas · {ComasesReal} compases · {BpmReal} BPM medidos\n" +
            $"Primer pulso a {PrimerPulsoSeg:F3} s\n\n" +
            $"Una nota por pulso: {BpmReal / 60.0:F2} por segundo.\n" +
            "BPM medido con scripts/tempo.py, no copiado de la descripción del autor.");
    }

    [MenuItem("Batería/Construir beatmap de demostración")]
    public static void Construir()
    {
        var piezas = Piezas();
        var bombo  = Buscar(piezas, "Bombo");
        var tarola = Buscar(piezas, "Tarola");
        var hihat  = Buscar(piezas, "HiHat", "Hi-Hat");

        if (bombo == null || tarola == null || hihat == null)
        {
            EditorUtility.DisplayDialog("Batería",
                "No encontré las piezas Bombo, Tarola y HiHat. Ejecuta primero " +
                "'Batería → Construir kit de 6 piezas'.", "Vale");
            return;
        }

        var notas = new List<Beatmap.Nota>();
        for (int c = 0; c < Compases; c++)
        {
            double b = c * 4.0;
            notas.Add(new Beatmap.Nota { beat = b + 0.0, pieza = bombo  });
            notas.Add(new Beatmap.Nota { beat = b + 1.0, pieza = tarola });
            notas.Add(new Beatmap.Nota { beat = b + 2.0, pieza = hihat  });
            notas.Add(new Beatmap.Nota { beat = b + 3.0, pieza = tarola });
        }

        Guardar(RutaBeatmap, AssetDatabase.LoadAssetAtPath<AudioClip>(RutaPista), 120.0, 4, notas,
            $"{notas.Count} notas · {Compases} compases · 120 BPM · {Compases * 2} segundos\n" +
            "Bombo, tarola, hi-hat, tarola. Una nota por pulso, nunca dos a la vez.");
    }

    static Dictionary<string, DrumKitPiece> Piezas() =>
        AssetDatabase.FindAssets("t:DrumKitPiece")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<DrumKitPiece>)
            .Where(p => p != null)
            .GroupBy(p => p.nombrePieza)
            .ToDictionary(g => g.Key, g => g.First());

    static DrumKitPiece Buscar(Dictionary<string, DrumKitPiece> piezas, params string[] nombres)
    {
        foreach (string n in nombres)
            if (piezas.TryGetValue(n, out var p)) return p;
        return piezas.Values.FirstOrDefault();
    }

    /// Crea o actualiza el beatmap y avisa de lo que quedó.
    static void Guardar(string ruta, AudioClip pista, double bpm, int pulsos,
                        List<Beatmap.Nota> notas, string detalle)
    {
        var bm = AssetDatabase.LoadAssetAtPath<Beatmap>(ruta);
        bool nuevo = bm == null;
        if (nuevo) bm = ScriptableObject.CreateInstance<Beatmap>();

        bm.pista = pista;
        bm.bpm = bpm;
        bm.pulsosPorCompas = pulsos;
        bm.notas = notas.ToArray();

        Directory.CreateDirectory(Path.GetDirectoryName(ruta));
        if (nuevo) AssetDatabase.CreateAsset(bm, ruta);
        EditorUtility.SetDirty(bm);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string msg = $"Beatmap creado: {ruta}\n\n{detalle}\n\n" +
                     (pista == null ? "SIN PISTA ASIGNADA." : $"Pista: {pista.name}");
        Debug.Log("[ConstruirBeatmapDemo] " + msg.Replace("\n", " "), bm);
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
        Selection.activeObject = bm;
    }
}
