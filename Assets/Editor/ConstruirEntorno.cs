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
    const string RutaCieloNoche = "Assets/Entorno/Cielo/skybox-night-2k.png";

    // Paleta del documento del equipo. Poco saturada a propósito: el proyecto se quedó con el
    // enfoque emocional, y un entorno de alto contraste empuja hacia la activación, no hacia
    // la regulación.
    static readonly Color AzulCielo = new Color(0.655f, 0.847f, 0.941f);
    static readonly Color VerdeMenta = new Color(0.659f, 0.835f, 0.729f);
    static readonly Color Lavanda = new Color(0.784f, 0.714f, 0.910f);
    static readonly Color Crema = new Color(1.000f, 0.973f, 0.906f);

    /// Cuánta luz emite la escena al ojo.
    ///
    /// LA LUMINANCIA ES EL PARÁMETRO QUE IMPORTA, no el color. La primera versión aplicó la
    /// paleta del equipo como SUPERFICIE y la escena quedó al 67 % de luminancia media, con el
    /// crema al 94 % — a tres puntos del papel blanco bajo el sol. Un monitor cómodo está al
    /// 21 %.
    ///
    /// En realidad virtual eso pesa el triple que en pantalla: el panel emite luz directamente
    /// a los ojos, llena el campo visual entero, y no hay adaptación posible porque el promedio
    /// del entorno ES la escena.
    ///
    /// Esos colores son ACENTOS, no fondos. En los modos oscuros la paleta se conserva como
    /// color de la luz y de los bordes, que es su función real.
    public enum Ambiente { Noche, Amanecer, Claro }

    [MenuItem("Batería/Entorno/Noche")]
    public static void ConstruirNoche() => Construir(Ambiente.Noche, false);

    [MenuItem("Batería/Entorno/Amanecer suave")]
    public static void ConstruirAmanecer() => Construir(Ambiente.Amanecer, false);

    [MenuItem("Batería/Entorno/Claro (el original)")]
    public static void ConstruirClaro() => Construir(Ambiente.Claro, true);

    [MenuItem("Batería/Entorno/Noche con gradas")]
    public static void ConstruirNocheGradas() => Construir(Ambiente.Noche, true);

    public static void Construir() => Construir(Ambiente.Noche, false);

    public static void Construir(Ambiente ambiente, bool conGradas)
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

        // Paleta por ambiente. Los HUES son los del documento del equipo en los tres; lo que
        // cambia es la LUMINANCIA, que es lo que fatiga.
        Color suelo, escenarioA, escenarioB, gradasA, gradasB, luzColor, cieloAmb, suelAmb;
        float luzInt;
        switch (ambiente)
        {
            case Ambiente.Noche:
                suelo      = new Color(0.055f, 0.063f, 0.090f);   // ~0.5 % de luminancia
                escenarioA = new Color(0.110f, 0.125f, 0.165f);
                escenarioB = new Color(0.075f, 0.110f, 0.130f);
                gradasA    = new Color(0.090f, 0.085f, 0.120f);
                gradasB    = new Color(0.070f, 0.090f, 0.105f);
                luzColor   = AzulCielo;                            // la paleta, como LUZ
                luzInt     = 0.55f;
                cieloAmb   = new Color(0.075f, 0.095f, 0.140f);
                suelAmb    = new Color(0.040f, 0.055f, 0.065f);
                break;
            case Ambiente.Amanecer:
                suelo      = new Color(0.180f, 0.195f, 0.225f);    // ~4 %
                escenarioA = new Color(0.260f, 0.265f, 0.290f);
                escenarioB = new Color(0.215f, 0.255f, 0.265f);
                gradasA    = new Color(0.230f, 0.215f, 0.270f);
                gradasB    = new Color(0.200f, 0.235f, 0.245f);
                luzColor   = Lavanda;
                luzInt     = 0.85f;
                cieloAmb   = new Color(0.190f, 0.215f, 0.270f);
                suelAmb    = new Color(0.120f, 0.145f, 0.150f);
                break;
            default:                                               // Claro: el original
                suelo      = Crema;
                escenarioA = Crema;   escenarioB = VerdeMenta;
                gradasA    = Lavanda; gradasB    = AzulCielo;
                luzColor   = Crema;
                luzInt     = 1.1f;
                cieloAmb   = AzulCielo;
                suelAmb    = VerdeMenta * 0.6f;
                break;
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
            go.transform.localPosition = Vector3.zero;

            // La tarima del modelo tiene su propio grosor, así que colocarlo en y=0 dejaba al
            // jugador y al kit HUNDIDOS por debajo de su superficie. Se mide la altura real de
            // la tarima bajo el punto donde está el jugador y se baja el escenario esa
            // cantidad, de modo que su superficie quede exactamente en y=0.
            //
            // Se mide y no se escribe a mano: si se cambia de modelo de escenario, sigue
            // cuadrando sin que nadie tenga que acordarse de ajustar un número.
            float alturaTarima = AlturaSuperficieEn(go, Vector2.zero, radio: 1.5f);
            if (!float.IsNegativeInfinity(alturaTarima))
            {
                go.transform.localPosition = new Vector3(0f, -alturaTarima, 0f);
                hechos.Add($"escenario bajado {alturaTarima:F3} m: su tarima queda en y=0");
            }
            else
            {
                avisos.Add("no encontré superficie de tarima bajo el jugador; " +
                           "el escenario queda en y=0 y puede que el kit se hunda");
            }
            Pintar(go, escenarioA, escenarioB);
        }

        // --- Gradas, lejanas y vacías --------------------------------------------------
        //
        // Un estadio lleno es activación, no regulación. Se dejan a ocho metros y detrás del
        // jugador: dan contexto de "estás tocando en algún sitio" sin crear público.
        var gradas = conGradas ? Cargar(RutaGradas, avisos) : null;
        if (!conGradas) hechos.Add("sin gradas: tapaban el cielo y el escenario solo se lee mejor");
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
                Pintar(go, gradasA, gradasB);
            }
            hechos.Add("tres bloques de gradas a 8 m, vacíos");
        }

        // --- Suelo ---------------------------------------------------------------------
        //
        // Sin suelo el jugador flota y la sensación de estar de pie se pierde, que es un
        // problema de comodidad y no solo estético.
        var suelo_ = suelo;
        var sueloGO = GameObject.CreatePrimitive(PrimitiveType.Plane);
        sueloGO.name = "Suelo";
        sueloGO.transform.SetParent(raiz.transform, false);
        sueloGO.transform.localScale = Vector3.one * 4f;
        Object.DestroyImmediate(sueloGO.GetComponent<Collider>());   // nada que colisionar en VR
        sueloGO.GetComponent<Renderer>().sharedMaterial = Material(suelo_, "Suelo");
        hechos.Add("suelo de 40 m");

        // --- Cielo ---------------------------------------------------------------------
        string rutaCielo = ambiente == Ambiente.Claro ? RutaCielo : RutaCieloNoche;
        var cielo = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaCielo);
        if (cielo == null && ambiente != Ambiente.Claro)
        {
            cielo = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaCielo);
            if (cielo != null) avisos.Add("no hay cielo nocturno; uso el de amanecer atenuado");
        }
        if (cielo == null) avisos.Add($"no encontré {rutaCielo}");
        else
        {
            var mat = new Material(Shader.Find("Skybox/Panoramic"));
            mat.SetTexture("_MainTex", cielo);
            // La exposición del cielo también cuenta para la luminancia total de la escena.
            if (mat.HasProperty("_Exposure"))
                mat.SetFloat("_Exposure", ambiente == Ambiente.Noche ? 0.35f
                                        : ambiente == Ambiente.Amanecer ? 0.6f : 1.0f);
            AssetDatabase.CreateAsset(mat, $"Assets/Entorno/Cielo/Cielo_{ambiente}.mat");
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
        luzGO.color = luzColor;
        luzGO.intensity = luzInt;
        luzGO.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = cieloAmb;
        RenderSettings.ambientEquatorColor = Color.Lerp(cieloAmb, suelAmb, 0.5f);
        RenderSettings.ambientGroundColor = suelAmb;
        hechos.Add("luz direccional suave y ambiente de tres tonos");

        EditorSceneManager.MarkSceneDirty(escena);

        string msg = "Entorno construido:\n\n  " + string.Join("\n  ", hechos);
        if (avisos.Count > 0) msg += "\n\nAvisos:\n  " + string.Join("\n  ", avisos);
        msg += $"\n\nAmbiente: {ambiente}. La luminancia es lo que fatiga en VR, no el " +
               "color: la versión clara quedaba al 67 % de media, con el crema al 94 %, " +
               "cuando un monitor cómodo está al 21 %.";
        Debug.Log("[ConstruirEntorno] " + msg.Replace("\n", " "), raiz);
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
        Selection.activeGameObject = raiz;
    }

    /// Altura de la superficie más alta del modelo dentro de un radio alrededor de (x,z).
    ///
    /// Se recorren los VÉRTICES de las mallas en vez de lanzar un rayo, porque el modelo no
    /// trae colliders y añadirlos solo para medir sería trabajo que luego hay que deshacer:
    /// en este proyecto la detección de golpe es por plano armado, no por colisión, y un
    /// collider suelto en la escena no aporta nada.
    static float AlturaSuperficieEn(GameObject go, Vector2 xz, float radio)
    {
        float mejor = float.NegativeInfinity;
        float r2 = radio * radio;

        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            var malla = mf.sharedMesh;
            if (malla == null) continue;
            var t = mf.transform;
            foreach (var v in malla.vertices)
            {
                Vector3 w = t.TransformPoint(v);
                Vector3 local = go.transform.InverseTransformPoint(w);
                float dx = local.x - xz.x, dz = local.z - xz.y;
                if (dx * dx + dz * dz > r2) continue;
                if (local.y > mejor) mejor = local.y;
            }
        }
        return mejor;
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
