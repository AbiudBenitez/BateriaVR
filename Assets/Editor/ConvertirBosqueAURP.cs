using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// Convierte los materiales del paquete de bosque de Built-in a URP.
///
/// El paquete es de 2019 y apunta a los shaders internos del pipeline antiguo: en URP todos
/// se renderizan magenta. El convertidor de Unity arregla los Standard, pero NO el shader
/// propio del paquete —"Fantasy Forest/StandardNoCulling"—, que es un surface shader generado
/// con Amplify. Los surface shaders no existen fuera de Built-in, así que ese hay que
/// sustituirlo a mano por uno escrito para URP.
///
/// Se hace por script y no a mano porque son seis materiales y el mapeo de propiedades
/// (_MainTex -> _BaseMap, _Color -> _BaseColor) es exactamente el tipo de paso que se olvida
/// en uno de ellos y luego cuesta media hora encontrar.
public static class ConvertirBosqueAURP
{
    const string Carpeta = "Assets/Fantasy Forest Environment Free Sample";

    [MenuItem("Batería/Entorno/Convertir bosque a URP")]
    public static void Convertir()
    {
        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        var follaje = Shader.Find("Bateria/FollajeURP");

        if (urpLit == null) { Debug.LogError("[Bosque] No encuentro el shader de URP. ¿Está URP instalado?"); return; }
        if (follaje == null) { Debug.LogError("[Bosque] No encuentro Bateria/FollajeURP. ¿Compiló el shader?"); return; }

        var guids = AssetDatabase.FindAssets("t:Material", new[] { Carpeta });
        if (guids.Length == 0)
        {
            Debug.LogError($"[Bosque] No hay materiales en {Carpeta}. ¿Se importó el paquete?");
            return;
        }

        var hechos = new List<string>();

        foreach (var g in guids)
        {
            string ruta = AssetDatabase.GUIDToAssetPath(g);
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) continue;

            // Se leen ANTES de cambiar el shader: al asignar otro shader, Unity descarta las
            // propiedades que el nuevo no declara, y la textura se perdería.
            Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            Color col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            float cut = m.HasProperty("_Cutoff") ? m.GetFloat("_Cutoff") : 0.5f;

            string antes = m.shader != null ? m.shader.name : "(ninguno)";
            bool esFollaje = antes.Contains("NoCulling")
                          || ruta.Contains("grassmesh")
                          || ruta.Contains("tree_branches");

            m.shader = esFollaje ? follaje : urpLit;

            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", col);
            if (esFollaje) m.SetFloat("_Cutoff", cut);
            else
            {
                // El follaje y la corteza no son metálicos ni brillantes. Dejarlos con los
                // valores por defecto de URP les da un brillo plástico que delata el truco.
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                if (tex != null) m.SetTexture("_MainTex", tex);
            }

            EditorUtility.SetDirty(m);
            hechos.Add($"{System.IO.Path.GetFileName(ruta)}: {antes} -> {m.shader.name}");
        }

        AssetDatabase.SaveAssets();
        string msg = $"{hechos.Count} materiales convertidos:\n  " + string.Join("\n  ", hechos);
        Debug.Log("[Bosque] " + msg);
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
    }
}
