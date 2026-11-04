using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// Monta la cortinilla en la escena, le crea su material y la conecta a `FlujoApp`.
///
/// SE HACE POR MENÚ POR EL MATERIAL, NO POR PEREZA. `Shader.Find` en tiempo de ejecución solo
/// encuentra lo que el APK incluye, y el APK incluye los shaders a los que algo de la escena
/// apunta. Un material creado en `Awake` funciona en el editor y devuelve null en el visor: ya
/// pasó con los aros de nota, y el síntoma —«no se ve»— no se parece a la causa. Creado aquí,
/// queda como asset, la escena lo referencia y el build lo arrastra.
///
/// Y EL MATERIAL NO ES UN UNLIT NEGRO CUALQUIERA. Tiene que llevar `ZWrite` apagado —si
/// escribiera profundidad, el texto que va dentro de la esfera quedaría recortado—, `ZTest
/// Always` —para tapar también el rótulo del tutorial, que está anclado al mundo— y `Cull Off`,
/// porque la esfera se mira desde dentro.
///
/// POR ESO EL SHADER ES PROPIO. La primera versión usó «Universal Render Pipeline/Unlit» y le
/// puso esos tres ajustes por código. Dos se aplicaron y el tercero no: ese shader NO TIENE
/// `_ZTest`, así que la asignación se perdió sin una queja y el material salió sometido a la
/// prueba de profundidad. `Bateria/Cortinilla` los lleva escritos dentro, donde no se pueden
/// perder al configurar un material.
public static class CablearCortinilla
{
    const string RutaMaterial = "Assets/Materials/Cortinilla.mat";

    [MenuItem("Batería/Cablear cortinilla")]
    public static void Montar()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var raices = escena.GetRootGameObjects();

        var camara = Camera.main
                     ?? raices.SelectMany(g => g.GetComponentsInChildren<Camera>(true))
                              .FirstOrDefault();
        if (camara == null)
        {
            EditorUtility.DisplayDialog("Batería",
                "No hay ninguna cámara en la escena. La cortinilla cuelga de la cámara: sin " +
                "ella no hay de dónde colgarla.\n\nAbre Cap04_Pad.unity.",
                "Vale");
            return;
        }

        var hechos = new System.Collections.Generic.List<string>();
        var material = MaterialNegro(hechos);

        // UNA SOLA CORTINILLA. Dos esferas negras con dos calendarios distintos darían un
        // fundido que va y viene, que es exactamente el parpadeo que `FundidoTests` prohíbe en
        // la aritmética y que aquí volvería por la puerta de atrás.
        var todas = raices.SelectMany(g => g.GetComponentsInChildren<Cortinilla>(true)).ToArray();
        for (int i = 1; i < todas.Length; i++)
        {
            Undo.DestroyObjectImmediate(todas[i]);
            hechos.Add("Cortinilla duplicada eliminada");
        }

        var cortinilla = todas.FirstOrDefault();
        if (cortinilla == null)
        {
            var host = raices.FirstOrDefault(g => g.name == "Cortinilla");
            if (host == null)
            {
                host = new GameObject("Cortinilla");
                // Solo si lo acabamos de crear: registrar como creado un objeto que ya estaba
                // haría que un Cmd+Z lo borrara con todo lo que llevara dentro.
                Undo.RegisterCreatedObjectUndo(host, "Crear cortinilla");
            }
            cortinilla = Undo.AddComponent<Cortinilla>(host);
            hechos.Add($"Cortinilla montada en '{host.name}'");
        }
        else hechos.Add("Cortinilla ya estaba");

        var so = new SerializedObject(cortinilla);
        so.FindProperty("camara").objectReferenceValue = camara;
        so.FindProperty("material").objectReferenceValue = material;
        so.ApplyModifiedProperties();
        hechos.Add($"Cámara: {camara.name}");

        // EL CAMPO DE FlujoApp ES LA MITAD DEL TRABAJO. Con la cortinilla en la escena pero sin
        // esta referencia, FlujoApp entra en Bienvenida, no tiene a quien pedirle que abra y
        // sigue de largo: la aplicación funcionaría igual que antes y el cableado parecería
        // hecho. Es el defecto que esta función existe para que no vuelva a pasar.
        var flujo = raices.SelectMany(g => g.GetComponentsInChildren<FlujoApp>(true))
                          .FirstOrDefault();
        if (flujo != null)
        {
            var soFlujo = new SerializedObject(flujo);
            soFlujo.FindProperty("cortinilla").objectReferenceValue = cortinilla;
            soFlujo.ApplyModifiedProperties();
            hechos.Add("FlujoApp conectado a la cortinilla");
        }
        else hechos.Add("NO hay FlujoApp en la escena: la cortinilla no se va a abrir sola");

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Selection.activeGameObject = cortinilla.gameObject;

        string msg = "Cortinilla:\n\n  " + string.Join("\n  ", hechos) +
                     "\n\nEscena guardada. La bienvenida y la despedida solo se ven en el visor " +
                     "o dándole a Play: las pruebas cubren el calendario, no la esfera.";
        Debug.Log("[Cortinilla] " + msg.Replace("\n", " "), cortinilla);
        EditorUtility.DisplayDialog("Batería", msg, "Vale");
    }

    /// El material negro, creado si no existe y reconfigurado si existe.
    ///
    /// Se vuelve a configurar siempre a propósito: un material es un archivo que alguien puede
    /// haber tocado en el inspector, y de los cuatro ajustes que lleva, tres no se ven mirándolo
    /// —solo se notan en el visor, tapando o dejando de tapar cosas.
    static Material MaterialNegro(System.Collections.Generic.List<string> hechos)
    {
        var shader = Shader.Find("Bateria/Cortinilla");
        bool propio = shader != null;
        if (!propio)
            shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");

        if (shader == null)
        {
            EditorUtility.DisplayDialog("Batería",
                "No encuentro ningún shader para la cortinilla. Sin material no pinta nada.",
                "Vale");
            return null;
        }

        var mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterial);
        bool nuevo = mat == null;
        if (nuevo)
        {
            System.IO.Directory.CreateDirectory("Assets/Materials");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, RutaMaterial);
        }

        mat.shader = shader;

        // Con el shader propio no hay nada que configurar: los tres ajustes van dentro de él.
        // Con el de URP hay que ponerlos a mano, y uno de ellos NO SE PUEDE.
        if (!propio)
        {
            var perdidas = new System.Collections.Generic.List<string>();
            Poner(mat, "_Surface", 1f, perdidas);                     // transparente
            Poner(mat, "_Blend", 0f, perdidas);                       // alfa
            Poner(mat, "_ZWrite", 0f, perdidas);
            Poner(mat, "_ZTest", (float)CompareFunction.Always, perdidas);
            Poner(mat, "_Cull", (float)CullMode.Off, perdidas);
            Poner(mat, "_AlphaClip", 0f, perdidas);
            Poner(mat, "_SrcBlend", (float)BlendMode.SrcAlpha, perdidas);
            Poner(mat, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha, perdidas);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "Transparent");

            // LO QUE NO SE PUDO PONER SE DICE. Saltarse en silencio una propiedad que el shader
            // no tiene es como se escapó la primera vez: el material parecía bien configurado y
            // le faltaba justo el ajuste que hace que la cortinilla tape.
            if (perdidas.Count > 0)
                hechos.Add($"Sin shader propio, estas no existen en {shader.name} y se quedan "
                           + $"sin poner: {string.Join(", ", perdidas)}. Con _ZTest entre ellas, "
                           + "la cortinilla no tapa lo que esté más cerca que la esfera.");
        }
        else hechos.Add("Shader Bateria/Cortinilla: ZTest, ZWrite y Cull van dentro del shader");

        // Justo por debajo de Overlay: la cortinilla va después de todo lo transparente de la
        // escena y antes de lo que se dibuje encima de todo a propósito.
        mat.renderQueue = (int)RenderQueue.Overlay - 1;

        // Arranca invisible. Si arrancara en negro, cualquier fotograma anterior a la primera
        // llamada de la cortinilla saldría tapado.
        var negro = new Color(0f, 0f, 0f, 0f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", negro);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", negro);

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        hechos.Add(nuevo ? $"Material creado en {RutaMaterial}"
                         : $"Material reconfigurado en {RutaMaterial}");
        return mat;
    }

    /// Pone la propiedad, y si el shader no la tiene lo APUNTA en vez de callarse.
    static void Poner(Material mat, string propiedad, float valor,
                      System.Collections.Generic.List<string> perdidas)
    {
        if (mat.HasProperty(propiedad)) mat.SetFloat(propiedad, valor);
        else perdidas.Add(propiedad);
    }
}
