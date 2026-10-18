using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Compone un claro de bosque alrededor del jugador.
///
/// SIN TERRENO Y SIN PASTO, a propósito. El paquete trae los dos y en Quest son justo lo que
/// no se puede pagar:
///
///   · El pasto usa recorte alfa. El GPU del visor es de mosaicos y el recorte le impide
///     descartar fragmentos tapados, así que sombrea CADA capa superpuesta. Un prado son
///     decenas de capas por píxel.
///   · El terreno de Unity no está pensado para móvil: su detalle y su pasto son carga de CPU,
///     y aquí el CPU ya lleva el audio, el seguimiento y el juicio de golpes.
///
/// Los árboles sí entran: son geometría opaca normal, y al estar lejos ocupan pocos píxeles.
/// Son los que dan la sensación orgánica que un escenario de polígonos planos no da.
public static class ConstruirBosque
{
    const string Raiz = "Entorno";
    const string Carpeta = "Assets/Fantasy Forest Environment Free Sample";

    [MenuItem("Batería/Entorno/Bosque al amanecer")]
    public static void Amanecer() => Construir(noche: false, arboles: true);

    [MenuItem("Batería/Entorno/Bosque de noche")]
    public static void Noche() => Construir(noche: true, arboles: true);

    [MenuItem("Batería/Entorno/Claro sin árboles (amanecer)")]
    public static void ClaroDia() => Construir(noche: false, arboles: false);

    [MenuItem("Batería/Entorno/Claro sin árboles (noche)")]
    public static void ClaroNoche() => Construir(noche: true, arboles: false);

    static void Construir(bool noche, bool arboles)
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

        var previo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == Raiz);
        if (previo != null)
        {
            if (!EditorUtility.DisplayDialog("Batería",
                    "Ya hay un entorno en la escena.\n\n¿Reemplazarlo por el bosque?",
                    "Reemplazar", "Cancelar")) return;
            Object.DestroyImmediate(previo);
        }

        var arbol = arboles ? Buscar<GameObject>("tree_1", ".prefab") : null;
        if (arboles && arbol == null)
        {
            EditorUtility.DisplayDialog("Batería",
                "No encuentro el prefab del árbol.\n\n" +
                "Importa el paquete y corre primero 'Batería → Entorno → Convertir bosque a URP'.",
                "Vale");
            return;
        }

        var raiz = new GameObject(Raiz);
        var hechos = new System.Collections.Generic.List<string>();

        // --- Suelo con textura ----------------------------------------------------------
        //
        // La textura del suelo es lo que más empuja hacia lo natural. Un plano de color plano
        // se lee como maqueta por muy bien iluminado que esté: en el mundo real ninguna
        // superficie grande es de un solo color.
        var suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
        suelo.name = "Suelo";
        suelo.transform.SetParent(raiz.transform, false);
        suelo.transform.localScale = Vector3.one * 6f;      // 60 m
        Object.DestroyImmediate(suelo.GetComponent<Collider>());

        var matSuelo = Buscar<Material>("dirt01", ".mat");
        if (matSuelo != null)
        {
            var copia = new Material(matSuelo);
            // Se repite la textura: estirar una imagen sobre sesenta metros la vuelve un
            // borrón y delata el plano.
            if (copia.HasProperty("_BaseMap")) copia.SetTextureScale("_BaseMap", Vector2.one * 20f);
            if (copia.HasProperty("_MainTex")) copia.SetTextureScale("_MainTex", Vector2.one * 20f);
            AssetDatabase.CreateAsset(copia, "Assets/Entorno/Bosque/SueloBosque.mat");
            suelo.GetComponent<Renderer>().sharedMaterial = copia;
            hechos.Add("suelo de 60 m con textura de tierra repetida 20x");
        }
        else hechos.Add("suelo de 60 m (sin textura: no encontré dirt01)");

        // --- Árboles --------------------------------------------------------------------
        //
        // En anillo y a distancia, dejando un claro donde está la batería. Los árboles cerca
        // taparían los pads y las notas, que es lo que el jugador tiene que mirar.
        Random.InitState(20261018);          // misma escena en cada ejecución
        int puestos = 0;
        var grupo = new GameObject("Arboles");
        grupo.transform.SetParent(raiz.transform, false);

        for (int anillo = 0; arbol != null && anillo < 3; anillo++)
        {
            float radio = 9f + anillo * 6f;
            int cuantos = 8 + anillo * 4;
            for (int i = 0; i < cuantos; i++)
            {
                float a = (i + Random.Range(-0.35f, 0.35f)) * 2f * Mathf.PI / cuantos;
                float r = radio + Random.Range(-1.8f, 1.8f);

                var go = (GameObject)PrefabUtility.InstantiatePrefab(arbol, grupo.transform);
                go.transform.localPosition = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                go.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                // Variación de tamaño: un bosque de árboles idénticos se lee como repetición,
                // que es otra de las cosas que delatan que no es real.
                go.transform.localScale = Vector3.one * Random.Range(0.8f, 1.45f);

                foreach (var c in go.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);    // nada que colisionar: aquí no se camina

                puestos++;
            }
        }
        hechos.Add(arbol != null
            ? $"{puestos} árboles en tres anillos de 9 a 21 m, con el claro libre"
            : "SIN ÁRBOLES: solo suelo, luz y niebla, para comparar");

        // Sin árboles la niebla tiene que cerrar antes: no hay nada que tape el borde del
        // suelo, y un plano cortado en seco a treinta metros delata la maqueta al instante.

        // Sin árboles la niebla tiene que cerrar antes: no hay nada que tape el borde del
        // suelo, y un plano cortado en seco a treinta metros delata la maqueta al instante.
        float extraNiebla = arbol != null ? 1f : 1.6f;

        // --- Luz ------------------------------------------------------------------------
        var luz = escena.GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<Light>(true))
            .FirstOrDefault(l => l.type == LightType.Directional);
        if (luz == null)
        {
            var go = new GameObject("Luz");
            go.transform.SetParent(raiz.transform, false);
            luz = go.AddComponent<Light>();
            luz.type = LightType.Directional;
        }

        if (noche)
        {
            // Luz de luna: muy tenue y azulada, rasante.
            luz.transform.rotation = Quaternion.Euler(22f, 150f, 0f);
            luz.color = new Color(0.62f, 0.72f, 1.00f);
            luz.intensity = 0.45f;
            RenderSettings.ambientSkyColor = new Color(0.085f, 0.105f, 0.160f);
            RenderSettings.ambientEquatorColor = new Color(0.065f, 0.080f, 0.110f);
            RenderSettings.ambientGroundColor = new Color(0.040f, 0.048f, 0.060f);
            RenderSettings.fogDensity = 0.040f * extraNiebla;
        }
        else
        {
            // Amanecer: el sol bajo y cálido es lo que da las sombras largas y el color
            // dorado que se lee como "temprano". Un sol en lo alto aplana la escena.
            luz.transform.rotation = Quaternion.Euler(14f, 35f, 0f);
            luz.color = new Color(1.00f, 0.88f, 0.72f);
            luz.intensity = 1.15f;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.47f, 0.56f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.37f, 0.35f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.18f, 0.15f);
            RenderSettings.fogDensity = 0.028f * extraNiebla;
        }
        luz.shadows = LightShadows.Soft;
        luz.shadowStrength = 0.75f;

        // La niebla hace doble trabajo aquí: da profundidad Y esconde el borde del suelo, que
        // si no se ve cortado en seco a treinta metros.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;

        // El cielo con su panorámica. La niebla toma el color del horizonte dentro de
        // Cielo.Poner: si no coinciden aparece una banda horizontal donde una acaba y el otro
        // empieza, y ese corte se ve más falso que no tener niebla.
        Cielo.Poner(noche, noche ? 0.55f : 0.72f);
        hechos.Add(noche ? "luz de luna rasante y niebla cerrada"
                         : "sol bajo y cálido de amanecer, sombras largas");

        // La escena ya trae su propio suelo y dos planos a la misma altura producen
        // z-fighting, que se ve como un cuadro parpadeando.
        var tapados = SuelosDuplicados.Apagar(raiz.transform);
        if (tapados.Count > 0)
            hechos.Add($"apagados {tapados.Count} suelos previos ({string.Join(", ", tapados.Select(g => g.name))}): " +
                       "dos planos a la misma altura parpadean");

        EditorSceneManager.MarkSceneDirty(escena);
        Selection.activeGameObject = raiz;

        string msg = $"Bosque {(noche ? "nocturno" : "al amanecer")}:\n\n  " +
                     string.Join("\n  ", hechos) +
                     "\n\nSin terreno y sin pasto a propósito: el pasto usa recorte alfa, que " +
                     "en el GPU de mosaicos del visor obliga a sombrear cada capa superpuesta.\n\n" +
                     "SIGUIENTE PASO: medir con FpsProbe en el visor antes de darlo por bueno.";
        Debug.Log("[Bosque] " + msg.Replace("\n", " "), raiz);
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
    }

    static T Buscar<T>(string nombre, string ext) where T : Object
    {
        var g = AssetDatabase.FindAssets(nombre, new[] { Carpeta })
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => p.EndsWith(ext, System.StringComparison.OrdinalIgnoreCase));
        return g == null ? null : AssetDatabase.LoadAssetAtPath<T>(g);
    }
}
