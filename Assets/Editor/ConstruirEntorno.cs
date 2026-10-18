using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Compone el entorno de la escena a partir de los assets libres.
///
/// El área de entorno dejó de modelar y pasó a integrar: diecisiete tareas seriales de modelado
/// no cabían en la ventana que queda, y componer con assets de licencia libre sí.
///
/// El criterio NO es que quede bonito, es que no estorbe. Un escenario cargado compite con las
/// notas y con los pads, que es justo lo que el jugador tiene que mirar.
public static class ConstruirEntorno
{
    const string Raiz = "Entorno";
    const string RutaStage = "Assets/Entorno/Modelos/stage.002.fbx";
    const string RutaGradas = "Assets/Entorno/Modelos/StadiumSits3.obj";
    const string RutaCielo = "Assets/Entorno/Cielo/skybox-morning-2k.png";

    // Paleta del documento del equipo. Poco saturada a propósito: el proyecto se quedó con el
    // enfoque emocional, y un entorno de alto contraste empuja hacia la activación, no hacia
    // la regulación.
    static readonly Color AzulCielo = new Color(0.655f, 0.847f, 0.941f);
    static readonly Color VerdeMenta = new Color(0.659f, 0.835f, 0.729f);
    static readonly Color Lavanda = new Color(0.784f, 0.714f, 0.910f);
    static readonly Color Crema = new Color(1.000f, 0.973f, 0.906f);

    [MenuItem("Batería/Construir entorno")]
    public static void Construir()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

        var previo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == Raiz);
        if (previo != null)
        {
            if (!EditorUtility.DisplayDialog("Batería",
                    "Ya existe un entorno en la escena.\n\n¿Reemplazarlo?",
                    "Reemplazar", "Cancelar")) return;
            Object.DestroyImmediate(previo);
        }

        var raiz = new GameObject(Raiz);
        var avisos = new System.Collections.Generic.List<string>();
        var hechos = new System.Collections.Generic.List<string>();

        // --- Escenario -----------------------------------------------------------------
        var stage = Cargar(RutaStage, avisos);
        if (stage != null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(stage, raiz.transform);
            go.name = "Escenario";
            // El kit vive en el origen; el escenario se coloca bajo él, no alrededor.
            go.transform.localPosition = new Vector3(0f, 0f, 0f);
            Pintar(go, Crema, VerdeMenta);
            hechos.Add("escenario colocado en el origen");
        }

        // --- Gradas, lejanas y vacías --------------------------------------------------
        //
        // Un estadio lleno es activación, no regulación. Se dejan a ocho metros y detrás del
        // jugador: dan contexto de "estás tocando en algún sitio" sin crear público.
        var gradas = Cargar(RutaGradas, avisos);
        if (gradas != null)
        {
            for (int i = 0; i < 3; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(gradas, raiz.transform);
                go.name = $"Gradas{i}";
                float ang = -40f + i * 40f;
                go.transform.localPosition = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0f, 8f);
                go.transform.localRotation = Quaternion.Euler(0f, ang + 180f, 0f);
                go.transform.localScale = Vector3.one * 1.4f;
                Pintar(go, Lavanda, AzulCielo);
            }
            hechos.Add("tres bloques de gradas a 8 m, vacíos");
        }

        // --- Suelo ---------------------------------------------------------------------
        //
        // Sin suelo el jugador flota y la sensación de estar de pie se pierde, que es un
        // problema de comodidad y no solo estético.
        var suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
        suelo.name = "Suelo";
        suelo.transform.SetParent(raiz.transform, false);
        suelo.transform.localScale = Vector3.one * 4f;
        Object.DestroyImmediate(suelo.GetComponent<Collider>());   // nada que colisionar en VR
        suelo.GetComponent<Renderer>().sharedMaterial = Material(Crema, "Suelo");
        hechos.Add("suelo de 40 m");

        // --- Cielo ---------------------------------------------------------------------
        var cielo = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaCielo);
        if (cielo == null) avisos.Add($"no encontré {RutaCielo}");
        else
        {
            var mat = new Material(Shader.Find("Skybox/Panoramic"));
            mat.SetTexture("_MainTex", cielo);
            AssetDatabase.CreateAsset(mat, "Assets/Entorno/Cielo/Cielo.mat");
            RenderSettings.skybox = mat;
            hechos.Add("cielo panorámico de 2048x1024");
        }

        // --- Luz -----------------------------------------------------------------------
        //
        // Suave y desde arriba. Una luz dura crea sombras marcadas sobre los pads y dificulta
        // ver dónde cae el anillo.
        var luzGO = escena.GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<Light>(true))
            .FirstOrDefault(l => l.type == LightType.Directional);
        if (luzGO == null)
        {
            var go = new GameObject("Luz");
            go.transform.SetParent(raiz.transform, false);
            luzGO = go.AddComponent<Light>();
            luzGO.type = LightType.Directional;
        }
        luzGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        luzGO.color = Crema;
        luzGO.intensity = 1.1f;
        luzGO.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = AzulCielo;
        RenderSettings.ambientEquatorColor = Crema;
        RenderSettings.ambientGroundColor = VerdeMenta * 0.6f;
        hechos.Add("luz direccional suave y ambiente de tres tonos");

        EditorSceneManager.MarkSceneDirty(escena);

        string msg = "Entorno construido:\n\n  " + string.Join("\n  ", hechos);
        if (avisos.Count > 0) msg += "\n\nAvisos:\n  " + string.Join("\n  ", avisos);
        msg += "\n\nLas gradas quedan vacías y a 8 m: dan contexto sin crear público, " +
               "que empujaría a la activación en vez de a la regulación.";
        Debug.Log("[ConstruirEntorno] " + msg.Replace("\n", " "), raiz);
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
        Selection.activeGameObject = raiz;
    }

    static GameObject Cargar(string ruta, System.Collections.Generic.List<string> avisos)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (go == null) avisos.Add($"no encontré {ruta}");
        return go;
    }

    /// Aplica la paleta alternando dos colores entre los materiales del modelo.
    ///
    /// Los assets no traen texturas, solo materiales de color plano, así que la paleta se
    /// aplica cambiando el color: no hay que editar ninguna imagen.
    static void Pintar(GameObject go, Color a, Color b)
    {
        int i = 0;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int m = 0; m < mats.Length; m++)
                mats[m] = Material(((i++ + m) % 2 == 0) ? a : b, $"{go.name}_{i}_{m}");
            r.sharedMaterials = mats;
        }
    }

    static Material Material(Color c, string nombre)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(sh) { name = nombre };
        mat.color = c;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        return mat;
    }
}
