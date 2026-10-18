using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Claro de bosque con el pack de vegetación de polígonos bajos.
///
/// Por qué este pack en vez del otro, con números medidos:
///
///   · 782 modelos contra 1. Un bosque de árboles idénticos se lee como repetición, y la
///     repetición es una de las cosas que delatan que algo no es real.
///   · Dos materiales y dos texturas de 30 KB en total, contra seis texturas de 6.3 MB. El
///     pack usa una paleta compartida: las UV apuntan a una cuadrícula de color, así que no
///     hay muestreo de texturas por hoja y el GPU puede agrupar los dibujados.
///   · Nada de recorte alfa. El follaje es geometría opaca, que es lo que el GPU de mosaicos
///     del visor sabe descartar cuando queda tapado.
///
/// El rendimiento no era lo que obligaba a cambiar: el bosque anterior ya iba a 72 fps
/// bloqueados. Esto es coherencia visual con unos pads que también son geometría simple.
public static class ConstruirClaroLowPoly
{
    const string Raiz = "Entorno";
    const string Pack = "Assets/HQP STUDIOS/Low Poly Trees and Vegetation - Pack";

    [MenuItem("Batería/Entorno/Claro low-poly (amanecer)")]
    public static void Dia() => Construir(noche: false);

    [MenuItem("Batería/Entorno/Claro low-poly (noche)")]
    public static void Noche() => Construir(noche: true);

    static void Construir(bool noche)
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

        var previo = escena.GetRootGameObjects().FirstOrDefault(g => g.name == Raiz);
        if (previo != null)
        {
            if (!EditorUtility.DisplayDialog("Batería",
                    "Ya hay un entorno en la escena.\n\n¿Reemplazarlo?", "Reemplazar", "Cancelar"))
                return;
            Object.DestroyImmediate(previo);
        }

        // Coníferas: su silueta vertical cierra el claro sin tapar el horizonte, que es por
        // donde entra la luz y lo que da sensación de espacio abierto.
        var arboles = Modelos("Models/Trees/Pine Trees", "Models/Trees/Fir Trees");
        var matas = Modelos("Models/Vegetation/Bushes");
        var rocas = Modelos("Models/Rocks");
        var montanas = Modelos("Models/Terrains").Where(g => g.name.StartsWith("Mountain")).ToList();
        var nubes = Modelos("Models/Terrains").Where(g => g.name.StartsWith("Cloud")).ToList();

        if (arboles.Count == 0)
        {
            EditorUtility.DisplayDialog("Batería",
                $"No encuentro modelos en {Pack}.\n\nImporta el pack antes de construir.", "Vale");
            return;
        }

        var raiz = new GameObject(Raiz);
        var hechos = new List<string>();
        Random.InitState(20261018);

        // --- Suelo -----------------------------------------------------------------------
        var suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
        suelo.name = "Suelo";
        suelo.transform.SetParent(raiz.transform, false);
        suelo.transform.localScale = Vector3.one * 6f;
        Object.DestroyImmediate(suelo.GetComponent<Collider>());

        // El suelo lleva el verde apagado de la paleta, no uno saturado. Un verde intenso
        // ocupando todo el campo inferior compite con las notas y con los pads.
        var matSuelo = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        var verde = noche ? new Color(0.085f, 0.115f, 0.090f) : new Color(0.255f, 0.310f, 0.215f);
        matSuelo.color = verde;
        if (matSuelo.HasProperty("_BaseColor")) matSuelo.SetColor("_BaseColor", verde);
        if (matSuelo.HasProperty("_Smoothness")) matSuelo.SetFloat("_Smoothness", 0.03f);
        AssetDatabase.CreateAsset(matSuelo, "Assets/Entorno/Bosque/SueloLowPoly.mat");
        suelo.GetComponent<Renderer>().sharedMaterial = matSuelo;
        hechos.Add("suelo de 60 m, verde apagado");

        // --- Árboles ---------------------------------------------------------------------
        var grupo = new GameObject("Arboles");
        grupo.transform.SetParent(raiz.transform, false);
        int puestos = 0;

        for (int anillo = 0; anillo < 3; anillo++)
        {
            float radio = 8.5f + anillo * 5.5f;
            int cuantos = 10 + anillo * 5;
            for (int i = 0; i < cuantos; i++)
            {
                float a = (i + Random.Range(-0.35f, 0.35f)) * 2f * Mathf.PI / cuantos;
                float r = radio + Random.Range(-1.6f, 1.6f);
                Colocar(arboles[Random.Range(0, arboles.Count)], grupo.transform,
                        new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r),
                        Random.Range(0.75f, 1.40f));
                puestos++;
            }
        }
        hechos.Add($"{puestos} coníferas de {arboles.Count} modelos distintos, tres anillos");

        // --- Matas y rocas en el claro ----------------------------------------------------
        //
        // Pocas y nunca cerca de los pads: lo que rompe el vacío del suelo son unos pocos
        // objetos dispersos, no una alfombra. Y cualquier cosa cerca del kit compite con lo
        // que el jugador tiene que mirar.
        var sueltos = new GameObject("Detalle");
        sueltos.transform.SetParent(raiz.transform, false);
        int det = 0;
        foreach (var lista in new[] { matas, rocas })
        {
            if (lista.Count == 0) continue;
            for (int i = 0; i < 14; i++)
            {
                // El frente queda LIBRE. El jugador mira hacia +Z, que es donde está el kit:
                // una roca ahí se interpone justo en lo que tiene que mirar y, al estar cerca,
                // encierra la vista en vez de abrirla. El detalle va a los lados y detrás.
                float a = Random.Range(0f, 2f * Mathf.PI);
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f)) < 50f)
                    a += Mathf.PI;                       // lo que caiga delante, se manda atrás

                float r = Random.Range(5.5f, 9.5f);      // antes 2.6 m: quedaba encima del kit
                Colocar(lista[Random.Range(0, lista.Count)], sueltos.transform,
                        new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r),
                        Random.Range(0.6f, 1.15f));
                det++;
            }
        }
        if (det > 0) hechos.Add($"{det} matas y rocas a 5.5-9.5 m, con el frente despejado");

        // --- Montañas del horizonte -------------------------------------------------------
        //
        // Un horizonte vacío no se lee como "lejos", se lee como "se acaba el mapa": sin nada
        // que dé escala, la niebla es solo un velo gris y el espacio no tiene fondo. Unas
        // siluetas lejanas convierten ese velo en distancia.
        //
        // Van A 95 METROS Y A ESCALA GRANDE. Es lo mismo que hace el ojo con una sierra real:
        // lo que da la sensación de lejanía no es el detalle, es el tamaño angular pequeño
        // combinado con la bruma. Al estar tan lejos ocupan pocos píxeles y cuestan poco.
        if (montanas.Count > 0)
        {
            var sierra = new GameObject("Montanas");
            sierra.transform.SetParent(raiz.transform, false);
            int puestasM = 0;

            // UNA MONTAÑA NO SE COLOCA POR SU ALTURA, SE COLOCA POR SU HUELLA.
            //
            // La versión anterior escalaba solo por el alto, y estos modelos son mucho más
            // anchos que altos: llevarlos a 28 m de alto los volvía enormes en planta y su
            // falda llegaba hasta el claro. El jugador acababa tocando dentro de la montaña.
            //
            // Ahora manda la DIMENSIÓN LIMITANTE: se calcula la escala que cumple el alto
            // deseado y la que cabe en el hueco de arco disponible, y se toma la menor. Luego
            // la distancia SALE DE la huella resultante, no al revés, de modo que el borde
            // interior de la sierra siempre queda más allá del margen libre.
            const float AltoM = 26f;        // alto deseado
            const float LibreM = 60f;       // nada de sierra por dentro de este radio
            int cuantasM = 8;

            float arco = 2f * Mathf.PI * LibreM / cuantasM;   // hueco por montaña, al mínimo

            for (int i = 0; i < cuantasM; i++)
            {
                var m = montanas[Random.Range(0, montanas.Count)];
                var tam = Medir(m);

                float porAlto = tam.y > 0.001f ? (AltoM * Random.Range(0.8f, 1.2f)) / tam.y : 1f;
                float anchoBruto = Mathf.Max(tam.x, tam.z);
                float porAncho = anchoBruto > 0.001f ? (arco * 1.8f) / anchoBruto : porAlto;
                float esc = Mathf.Min(porAlto, porAncho);

                float mitadAncho = anchoBruto * esc * 0.5f;
                // La distancia se deduce: centro = margen libre + media huella. Así el faldón
                // nunca entra en el claro, mida lo que mida el modelo.
                float r = LibreM + mitadAncho + Random.Range(0f, 18f);

                float a = i * 2f * Mathf.PI / cuantasM + Random.Range(-0.10f, 0.10f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(m, sierra.transform);
                go.transform.localPosition = new Vector3(Mathf.Cos(a) * r, -4f, Mathf.Sin(a) * r);
                go.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                go.transform.localScale = Vector3.one * esc;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var r2 in go.GetComponentsInChildren<Renderer>(true))
                    r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                puestasM++;
            }

            var med = Medir(montanas[0]);
            hechos.Add($"{puestasM} montañas en el horizonte, nada dentro de {LibreM:F0} m " +
                       $"(el modelo mide {med.x:F1} ancho x {med.y:F1} alto en bruto)");
        }

        // --- Árboles lejanos de frente ------------------------------------------------------
        //
        // El frente estaba despejado de DETALLE CERCANO, que es lo correcto, pero eso dejó el
        // horizonte frontal desnudo mientras los lados y la espalda sí tenían masa. Lo que
        // molesta cerca ayuda lejos: a treinta metros un grupo de árboles da profundidad sin
        // interponerse en nada.
        if (arboles.Count > 0)
        {
            var fondo = new GameObject("ArbolesLejanos");
            fondo.transform.SetParent(raiz.transform, false);
            int lejos = 0;
            for (int i = 0; i < 26; i++)
            {
                // Sector frontal amplio, de -75° a +75° respecto a +Z.
                float grados = 90f + Random.Range(-75f, 75f);
                float a = grados * Mathf.Deg2Rad;
                float r = Random.Range(26f, 48f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(
                    arboles[Random.Range(0, arboles.Count)], fondo.transform);
                go.transform.localPosition = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                go.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                go.transform.localScale = Vector3.one * Random.Range(1.1f, 2.0f);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                // Sin sombras a esa distancia: no se distinguen y cada una cuesta un dibujado
                // extra en el mapa de sombras.
                foreach (var r2 in go.GetComponentsInChildren<Renderer>(true))
                    r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lejos++;
            }
            hechos.Add($"{lejos} árboles de fondo al frente, de 26 a 48 m, sin sombras");
        }

        // --- Nubes --------------------------------------------------------------------------
        if (nubes.Count > 0)
        {
            var cielo = new GameObject("Nubes");
            cielo.transform.SetParent(raiz.transform, false);
            // Las nubes van POR ENCIMA de las montañas, no a su altura: a 25 m se cruzaban
            // con las crestas y las dos cosas se estorbaban. A 55 m quedan despejadas.
            for (int i = 0; i < 6; i++)
            {
                var n = nubes[0];
                float esc = EscalaParaAltura(n, 5f * Random.Range(0.8f, 1.3f));

                float a = Random.Range(0f, 2f * Mathf.PI);
                float r = Random.Range(40f, 70f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(n, cielo.transform);
                go.transform.localPosition = new Vector3(Mathf.Cos(a) * r,
                                                         Random.Range(50f, 70f),
                                                         Mathf.Sin(a) * r);
                go.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                go.transform.localScale = Vector3.one * esc;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var r2 in go.GetComponentsInChildren<Renderer>(true))
                    r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var medN = Medir(nubes[0]);
            hechos.Add($"6 nubes de 5 m a 50-70 m de altura, por encima de las montañas " +
                       $"(el modelo mide {medN.x:F1}x{medN.y:F1} m en bruto)");
        }

        // --- Luz y niebla ------------------------------------------------------------------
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
            luz.transform.rotation = Quaternion.Euler(24f, 150f, 0f);
            luz.color = new Color(0.60f, 0.72f, 1.00f);
            luz.intensity = 0.50f;
            RenderSettings.ambientSkyColor = new Color(0.090f, 0.110f, 0.165f);
            RenderSettings.ambientEquatorColor = new Color(0.070f, 0.085f, 0.115f);
            RenderSettings.ambientGroundColor = new Color(0.042f, 0.052f, 0.058f);
            RenderSettings.fogDensity = 0.016f;
        }
        else
        {
            luz.transform.rotation = Quaternion.Euler(16f, 35f, 0f);
            luz.color = new Color(1.00f, 0.90f, 0.76f);
            luz.intensity = 1.10f;
            RenderSettings.ambientSkyColor = new Color(0.44f, 0.49f, 0.57f);
            RenderSettings.ambientEquatorColor = new Color(0.39f, 0.39f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.21f, 0.22f, 0.17f);
            RenderSettings.fogDensity = 0.011f;
        }
        luz.shadows = LightShadows.Soft;
        luz.shadowStrength = 0.70f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;

        // El cielo con su panorámica, y la niebla tomando el color de su horizonte: sin eso
        // aparece una banda donde la niebla acaba y el cielo empieza.
        Cielo.Poner(noche, noche ? 0.55f : 0.72f);
        hechos.Add(noche ? "cielo nocturno con luna, niebla empalmada al horizonte"
                         : "cielo de amanecer con nubes, niebla empalmada al horizonte");

        var tapados = SuelosDuplicados.Apagar(raiz.transform);
        if (tapados.Count > 0)
            hechos.Add($"apagados {tapados.Count} suelos previos: dos planos a la misma altura parpadean");

        EditorSceneManager.MarkSceneDirty(escena);
        Selection.activeGameObject = raiz;

        string msg = $"Claro low-poly {(noche ? "nocturno" : "al amanecer")}:\n\n  " +
                     string.Join("\n  ", hechos);
        Debug.Log("[LowPoly] " + msg.Replace("\n", " "), raiz);
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
    }

    /// Tamaño real del modelo en metros, recorriendo sus mallas.
    ///
    /// Hace falta porque un prefab puede venir a cualquier escala nativa: la nube medía mucho
    /// más de lo que yo supuse, y multiplicarla por 12 la puso del tamaño de una montaña. Las
    /// escalas no se escriben a ojo, se calculan de la medida contra el tamaño que se quiere.
    static Vector3 Medir(GameObject prefab)
    {
        var b = new Bounds();
        bool primero = true;
        foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var mb = mf.sharedMesh.bounds;
            // Escala propia del prefab incluida: algunos vienen ya escalados por dentro.
            var centro = Vector3.Scale(mb.center, mf.transform.lossyScale);
            var tam = Vector3.Scale(mb.size, mf.transform.lossyScale);
            var actual = new Bounds(centro, tam);
            if (primero) { b = actual; primero = false; } else b.Encapsulate(actual);
        }
        return primero ? Vector3.one : b.size;
    }

    /// Factor que lleva el modelo a una altura dada en metros.
    static float EscalaParaAltura(GameObject prefab, float alturaMetros)
    {
        float alto = Medir(prefab).y;
        return alto > 0.001f ? alturaMetros / alto : 1f;
    }

    static void Colocar(GameObject modelo, Transform padre, Vector3 pos, float escala)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(modelo, padre);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        go.transform.localScale = Vector3.one * escala;
        // Aquí no se camina ni se colisiona: la detección de golpe es por plano armado.
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
    }

    static List<GameObject> Modelos(params string[] subcarpetas)
    {
        var fuera = new List<GameObject>();
        foreach (var sub in subcarpetas)
        {
            string ruta = $"{Pack}/{sub}";
            if (!AssetDatabase.IsValidFolder(ruta)) continue;
            foreach (var g in AssetDatabase.FindAssets("t:GameObject", new[] { ruta }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                // Sin nieve: el proyecto se quedó con el enfoque emocional y una escena nevada
                // lee como fría, que empuja justo al lado contrario de la calma.
                if (go != null && !go.name.Contains("Snow")) fuera.Add(go);
            }
        }
        return fuera;
    }
}
