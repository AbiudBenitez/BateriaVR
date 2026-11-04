using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// Crea los assets de Beatmap desde los JSON que escribe gen_practica.py.
///
/// El JSON y el WAV salen de la misma definición en Python, así que no pueden discrepar. Este
/// importador solo traduce: no decide nada sobre tempos ni posiciones.
public static class ImportarPractica
{
    const string Carpeta = "Assets/Audio/Practica";
    const string RutaCatalogo = "Assets/Audio/Practica/Catalogo.asset";

    [Serializable] class NotaJson { public double beat; public string pieza; }

    [Serializable]
    class BeatmapJson
    {
        public string nombre;
        public string titulo;
        public double bpm;
        public int pulsosPorCompas;
        public string pista;
        public NotaJson[] notas;
    }

    [MenuItem("Batería/Importar pistas de práctica")]
    public static void Importar()
    {
        if (!Directory.Exists(Carpeta))
        {
            EditorUtility.DisplayDialog("Batería",
                $"No existe {Carpeta}.\n\nCorre antes:\n" +
                "  python scripts/gen_practica.py", "Vale");
            return;
        }

        var piezas = AssetDatabase.FindAssets("t:DrumKitPiece")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<DrumKitPiece>)
            .Where(p => p != null)
            .GroupBy(p => p.nombrePieza)
            .ToDictionary(g => g.Key, g => g.First());

        var hechas = new List<string>();
        var avisos = new List<string>();

        foreach (string json in Directory.GetFiles(Carpeta, "*.json"))
        {
            if (Path.GetFileName(json) == "indice.json") continue;

            var d = JsonUtility.FromJson<BeatmapJson>(File.ReadAllText(json));
            if (d == null || d.notas == null) { avisos.Add($"{json}: ilegible"); continue; }

            string rutaPista = $"{Carpeta}/{d.pista}";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(rutaPista);
            if (clip == null) { avisos.Add($"{d.nombre}: falta {d.pista}"); continue; }

            var notas = new List<Beatmap.Nota>();
            bool faltaPieza = false;
            foreach (var n in d.notas)
            {
                if (!piezas.TryGetValue(n.pieza, out var p))
                {
                    if (!faltaPieza) avisos.Add($"{d.nombre}: no existe la pieza '{n.pieza}'");
                    faltaPieza = true;
                    continue;
                }
                notas.Add(new Beatmap.Nota { beat = n.beat, pieza = p });
            }

            string rutaAsset = $"{Carpeta}/{d.nombre}.asset";
            var bm = AssetDatabase.LoadAssetAtPath<Beatmap>(rutaAsset);
            bool nuevo = bm == null;
            if (nuevo) bm = ScriptableObject.CreateInstance<Beatmap>();

            bm.pista = clip;
            // El titulo del JSON, que es donde lo escribe gen_practica.py. El pad del selector
            // no lo usa -no cabe en 12 cm- pero es lo que hay que ensenar el dia que haya una
            // pantalla donde quepa, y copiarlo cuesta una linea.
            bm.titulo = string.IsNullOrEmpty(d.titulo) ? d.nombre : d.titulo;
            bm.bpm = d.bpm;
            bm.pulsosPorCompas = d.pulsosPorCompas;
            bm.notas = notas.ToArray();

            if (nuevo) AssetDatabase.CreateAsset(bm, rutaAsset);
            EditorUtility.SetDirty(bm);
            hechas.Add($"{d.nombre}  {d.bpm} BPM  {notas.Count} notas");
        }

        // --- EL CATALOGO ----------------------------------------------------------------
        //
        // SE RELLENA AQUI Y NO A MANO. El selector necesita saber que pistas hay, y un barrido en
        // tiempo de ejecucion no sirve: AssetDatabase no existe en el APK y Resources.LoadAll
        // metria los 28 MB de WAV en la carga inicial para ensenar cuatro rotulos. Rellenado por
        // el importador, la escena lo referencia y Unity mete en la build lo que esta aqui.
        //
        // ORDENADO POR NOMBRE DE ARCHIVO: 01, 02, 03, 04, que es el orden de dificultad con el
        // que gen_practica.py las numera y el unico que no depende de en que orden le devolvio
        // los archivos el sistema.
        var pistas = AssetDatabase.FindAssets("t:Beatmap", new[] { Carpeta })
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<Beatmap>)
            .Where(b => b != null)
            .ToArray();

        var catalogo = AssetDatabase.LoadAssetAtPath<Catalogo>(RutaCatalogo);
        bool catalogoNuevo = catalogo == null;
        if (catalogoNuevo) catalogo = ScriptableObject.CreateInstance<Catalogo>();

        catalogo.pistas = pistas;
        if (catalogoNuevo) AssetDatabase.CreateAsset(catalogo, RutaCatalogo);
        EditorUtility.SetDirty(catalogo);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string catalogoDice = $"Catalogo con {pistas.Length} pista(s): " +
            string.Join(", ", pistas.Select(p => Catalogo.EtiquetaDe(p.name)));
        if (pistas.Length > 4)
            catalogoDice += $"\n  OJO: en el selector caben 4; las ultimas no se van a ver.";

        string msg = hechas.Count > 0
            ? "Beatmaps importados:\n\n  " + string.Join("\n  ", hechas)
            : "No se importó ninguno.";
        msg += "\n\n  " + catalogoDice;
        if (avisos.Count > 0) msg += "\n\nAvisos:\n  " + string.Join("\n  ", avisos);

        Debug.Log("[ImportarPractica] " + msg.Replace("\n", " "));
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
    }
}
