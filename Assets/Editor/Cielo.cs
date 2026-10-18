using UnityEditor;
using UnityEngine;

/// Pone el cielo y hace que la niebla empalme con su horizonte.
///
/// LA NIEBLA TIENE QUE LLEVAR EL COLOR DEL HORIZONTE DEL CIELO. Si no, aparece una banda
/// horizontal donde la niebla termina y el cielo empieza, y ese corte se ve más falso que no
/// tener niebla: en la realidad la bruma y el cielo son lo mismo a distancia.
///
/// Los colores NO están escritos a ojo: salen de promediar la franja central de cada
/// panorámica, que en una imagen equirectangular es el horizonte.
public static class Cielo
{
    const string Morning = "Assets/Entorno/Cielo/skybox-morning-2k.png";
    const string Night = "Assets/Entorno/Cielo/skybox-night-2k.png";

    // Medidos de las propias imágenes con scripts/, no elegidos a mano.
    static readonly Color HorizonteDia = new Color(0.976f, 0.872f, 0.763f);
    static readonly Color HorizonteNoche = new Color(0.177f, 0.227f, 0.405f);

    /// Exposición del cielo. La panorámica de amanecer es muy clara —el horizonte está al 97 %
    /// de blanco— y a exposición 1 llena el campo visual de luz, que es lo que cansaba la vista
    /// en la primera versión del entorno.
    public static Material Poner(bool noche, float exposicion)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(noche ? Night : Morning);
        if (tex == null)
        {
            // Sin panorámica, el procedural de Unity: da degradado y disco solar, sigue a la
            // luz direccional y no cuesta una textura. Es el que usan las demos del pack.
            var proc = new Material(Shader.Find("Skybox/Procedural"));
            proc.SetFloat("_SunSize", 0.04f);
            proc.SetFloat("_AtmosphereThickness", noche ? 0.4f : 1.4f);
            proc.SetColor("_SkyTint", noche ? new Color(0.25f, 0.30f, 0.50f)
                                            : new Color(0.62f, 0.68f, 0.78f));
            proc.SetFloat("_Exposure", noche ? 0.25f : 0.85f);
            RenderSettings.skybox = proc;
            AplicarNiebla(noche, exposicion);
            return proc;
        }

        var mat = new Material(Shader.Find("Skybox/Panoramic"));
        mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", exposicion);
        string ruta = $"Assets/Entorno/Cielo/Cielo_{(noche ? "Noche" : "Amanecer")}.mat";
        AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CreateAsset(mat, ruta);
        RenderSettings.skybox = mat;
        AplicarNiebla(noche, exposicion);
        return mat;
    }

    static void AplicarNiebla(bool noche, float exposicion)
    {
        var h = noche ? HorizonteNoche : HorizonteDia;
        // La exposición del cielo también oscurece lo que se ve, así que la niebla tiene que
        // bajar con ella o vuelve a aparecer la banda.
        RenderSettings.fogColor = h * Mathf.Clamp01(exposicion);
    }
}
