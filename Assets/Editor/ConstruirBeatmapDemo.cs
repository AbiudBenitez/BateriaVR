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
/// El patrón es el rock básico de ocho tiempos, que es lo primero que aprende cualquiera en
/// una batería: bombo en 1 y 3, tarola en 2 y 4, hi-hat en cada pulso.
public static class ConstruirBeatmapDemo
{
    const string RutaBeatmap = "Assets/Audio/Pruebas/Beatmap_Demo.asset";
    const string RutaPista   = "Assets/Audio/Pruebas/Metronomo_120BPM.wav";
    const int Compases = 16;                 // 32 segundos a 120 BPM

    [MenuItem("Batería/Construir beatmap de demostración")]
    public static void Construir()
    {
        var piezas = AssetDatabase.FindAssets("t:DrumKitPiece")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<DrumKitPiece>)
            .Where(p => p != null)
            .ToDictionary(p => p.nombrePieza, p => p);

        DrumKitPiece Buscar(params string[] nombres)
        {
            foreach (string n in nombres)
                if (piezas.TryGetValue(n, out var p)) return p;
            return piezas.Values.FirstOrDefault();
        }

        var bombo  = Buscar("Bombo");
        var tarola = Buscar("Tarola");
        var hihat  = Buscar("HiHat", "Hi-Hat");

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
            notas.Add(new Beatmap.Nota { beat = b + 2.0, pieza = bombo  });
            notas.Add(new Beatmap.Nota { beat = b + 3.0, pieza = tarola });
            for (int p = 0; p < 4; p++)
                notas.Add(new Beatmap.Nota { beat = b + p, pieza = hihat });
        }

        var bm = AssetDatabase.LoadAssetAtPath<Beatmap>(RutaBeatmap);
        bool nuevo = bm == null;
        if (nuevo) bm = ScriptableObject.CreateInstance<Beatmap>();

        bm.pista           = AssetDatabase.LoadAssetAtPath<AudioClip>(RutaPista);
        bm.bpm             = 120.0;
        bm.pulsosPorCompas = 4;
        bm.notas           = notas.ToArray();

        Directory.CreateDirectory(Path.GetDirectoryName(RutaBeatmap));
        if (nuevo) AssetDatabase.CreateAsset(bm, RutaBeatmap);
        EditorUtility.SetDirty(bm);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string msg = $"Beatmap creado: {RutaBeatmap}\n\n" +
                     $"{notas.Count} notas · {Compases} compases · 120 BPM · " +
                     $"{Compases * 2} segundos\n\n" +
                     "Rock básico de ocho tiempos: bombo en 1 y 3, tarola en 2 y 4, " +
                     "hi-hat en cada pulso.\n\n" +
                     (bm.pista == null
                        ? "NO ENCONTRÉ LA PISTA. Asigna el metrónomo a mano."
                        : $"Pista: {bm.pista.name}");
        Debug.Log("[ConstruirBeatmapDemo] " + msg.Replace("\n", " "), bm);
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
        Selection.activeObject = bm;
    }
}
