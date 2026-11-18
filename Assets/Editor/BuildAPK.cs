using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// Compila el APK con los ajustes fijados, desde el menú o desde la línea de comandos.
///
/// Existe para que el build sea reproducible. Compilar a mano desde Build Profiles funciona,
/// pero depende de que los interruptores estén como deben, y varios de ellos —ARM64, IL2CPP,
/// Vulkan— forman parte del presupuesto de latencia: si alguien los cambia y compila, la app
/// arranca igual y las mediciones dejan de describir el sistema que se cree estar midiendo.
/// Aquí se comprueban antes de compilar y el build falla si no cuadran.
public static class BuildAPK
{
    const string Salida = "Builds/bateria.apk";

    /// Tamaño real del APK en disco.
    ///
    /// NO se usa BuildSummary.totalSize: ése mide el staging sin comprimir y engaña por un
    /// factor de veinte. Reportaba 881 MB para un APK de 43.
    static double MegasDelApk =>
        File.Exists(Salida) ? new FileInfo(Salida).Length / (1024.0 * 1024.0) : 0;

    [MenuItem("Batería/Compilar APK de diagnóstico")]
    public static void DesdeMenuDiagnostico() => Construir(diagnostico: true);

    [MenuItem("Batería/Compilar APK")]
    public static void DesdeMenu() => Construir(diagnostico: false);

    static void Construir(bool diagnostico)
    {
        var reporte = Compilar(diagnostico);
        if (reporte == null) return;

        bool ok = reporte.summary.result == BuildResult.Succeeded;
        EditorUtility.DisplayDialog("Batería",
            ok
                ? $"APK compilado.\n\n{Salida}\n" +
                  $"{MegasDelApk:F1} MB en " +
                  $"{reporte.summary.totalTime.TotalMinutes:F1} min.\n\n" +
                  "Para instalarlo:\n  $ADB install -r " + Salida
                  + (diagnostico
                     ? "\n\nES UNA BUILD DE DIAGNOSTICO: los Debug.Log llegan a adb logcat.\n" +
                       "Leelos con  ./scripts/quest.sh log"
                     : "\n\nBuild limpia. Si necesitas ver los Debug.Log, usa " +
                       "'Compilar APK de diagnostico'.")
                : $"El build falló: {reporte.summary.result}.\nRevisa la consola.",
            "Vale");
    }

    /// Punto de entrada para batchmode:
    ///   Unity -batchmode -quit -projectPath &lt;ruta&gt; -executeMethod BuildAPK.DesdeLinea -logFile -
    public static void DesdeLinea()
    {
        var reporte = Compilar();
        bool ok = reporte != null && reporte.summary.result == BuildResult.Succeeded;
        // El código de salida es lo único que ve un script que llame a esto.
        EditorApplication.Exit(ok ? 0 : 1);
    }

    static BuildReport Compilar(bool diagnostico = false)
    {
        string[] escenas = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (escenas.Length == 0)
        {
            Debug.LogError("[BuildAPK] No hay escenas habilitadas en Build Profiles. " +
                           "El APK arrancaría en negro.");
            return null;
        }

        if (!Verificar()) return null;

        Directory.CreateDirectory(Path.GetDirectoryName(Salida) ?? "Builds");

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            Debug.Log("[BuildAPK] Cambiando la plataforma activa a Android. " +
                      "La primera vez reimporta todos los assets y tarda varios minutos.");
            EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.Android, BuildTarget.Android);
        }

        Debug.Log($"[BuildAPK] Compilando {escenas.Length} escena(s)" +
                  (diagnostico ? " EN MODO DIAGNOSTICO" : "") + ": " +
                  string.Join(", ", escenas));

        // BATCHMODE SE LLEVA LOS preloadedAssets DE XR, Y HASTA AHORA ERA UNA TAREA MANUAL.
        //
        // Al correr Unity en batchmode las dos referencias de OpenXR desaparecen de
        // ProjectSettings.asset. El README decia "revisa despues y revierte con git", y eso
        // tiene dos problemas: hay que acordarse, y cuando te acuerdas el APK ya se compilo.
        // El 18-nov costo dos builds y un rato de dudar si el APK servia.
        //
        // Se anotan antes y se reponen despues, haya ido bien o mal. Y si al empezar ya
        // faltaban, el build se detiene: compilar sin ellas es compilar algo que puede no
        // entrar en realidad virtual, y eso no se nota hasta ponerse el visor.
        var preCargados = PlayerSettings.GetPreloadedAssets();
        int cuantosXR = preCargados.Count(a => a != null && EsAjusteDeXR(a));
        if (cuantosXR == 0)
        {
            Debug.LogError(
                "[BuildAPK] ProjectSettings no tiene los assets precargados de XR. Una corrida " +
                "anterior en batchmode se los llevo. Repon el archivo antes de compilar:\n" +
                "    git checkout -- ProjectSettings/ProjectSettings.asset");
            return null;
        }

        var reporte = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = escenas,
            locationPathName = Salida,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            // UNA BUILD DE RELEASE NO REENVIA Debug.Log A LOGCAT.
            //
            // Todos los mensajes de diagnostico del proyecto —[FlujoApp], [MenuPads],
            // [ArranqueTutorial]— son invisibles en una build normal. Pedir el log de algo que
            // no puede aparecer costo cuatro vueltas de prueba a ciegas.
            //
            // La build normal se queda limpia para la demostracion; la de diagnostico enciende
            // Development, que es lo que hace que los Debug.Log lleguen a adb logcat.
            options = diagnostico ? BuildOptions.Development : BuildOptions.None,
        });

        // Se reponen SIEMPRE, aunque el build falle: si no, la siguiente corrida se encuentra
        // el archivo despojado y se detiene por la guarda de arriba.
        var despues = PlayerSettings.GetPreloadedAssets();
        if (despues.Count(a => a != null && EsAjusteDeXR(a)) < cuantosXR)
        {
            PlayerSettings.SetPreloadedAssets(preCargados);
            AssetDatabase.SaveAssets();
            Debug.Log("[BuildAPK] Repuestos los assets precargados de XR, que batchmode se " +
                      "habia llevado.");
        }

        var r = reporte.summary;
        if (r.result == BuildResult.Succeeded)
            Debug.Log($"[BuildAPK] OK. {Salida} · {MegasDelApk:F1} MB · " +
                      $"{r.totalTime.TotalMinutes:F1} min");
        else
            Debug.LogError($"[BuildAPK] Falló: {r.result}. {r.totalErrors} error(es).");

        return reporte;
    }

    /// Si ese objeto precargado es un ajuste de XR.
    ///
    /// SE RECONOCE POR SU RUTA Y NO POR SU TIPO. Los tipos concretos viven en los paquetes de
    /// XR y referenciarlos desde aqui ataria este archivo a que esos paquetes esten
    /// instalados; con la ruta basta y no añade dependencias.
    static bool EsAjusteDeXR(UnityEngine.Object activo)
    {
        string ruta = AssetDatabase.GetAssetPath(activo) ?? "";
        return ruta.Contains("XR") || ruta.Contains("OpenXR");
    }

    /// Los ajustes que forman parte del presupuesto de latencia. Si alguno se movió, el build
    /// se detiene: es preferible no compilar a compilar algo que mide otra cosa.
    static bool Verificar()
    {
        bool ok = true;

        void Exigir(bool condicion, string queja)
        {
            if (condicion) return;
            Debug.LogError($"[BuildAPK] {queja}");
            ok = false;
        }

        Exigir(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)
                   == ScriptingImplementation.IL2CPP,
               "El Scripting Backend no es IL2CPP. Con Mono el APK no arranca en Quest.");

        Exigir(PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64,
               "Target Architectures debe ser solo ARM64.");

        var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
        Exigir(apis.Length > 0 && apis[0] == UnityEngine.Rendering.GraphicsDeviceType.Vulkan,
               "La primera Graphics API debe ser Vulkan.");
        Exigir(apis.All(a => a != UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3),
               "OpenGLES3 sigue en la lista de Graphics APIs. Si Vulkan falla al arrancar, el " +
               "visor cae al camino lento en silencio y las mediciones dejan de valer.");

        // Se lee el AJUSTE DEL PROYECTO, no AudioSettings.GetConfiguration().
        //
        // GetConfiguration devuelve la configuración del dispositivo de audio en uso, y en
        // batchmode no hay dispositivo: devolvía 44100 y avisaba de un problema inexistente
        // mientras AudioManager.asset decía 48000. Un aviso falso en cada build enseña a
        // ignorar los avisos, que es peor que no avisar.
        var audio = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")
                                 .FirstOrDefault();
        if (audio != null)
        {
            var so = new SerializedObject(audio);
            int sr = so.FindProperty("m_SampleRate")?.intValue ?? 0;
            int buf = so.FindProperty("m_RequestedDSPBufferSize")?.intValue ?? 0;

            if (sr != 0 && sr != 48000)
                Debug.LogWarning($"[BuildAPK] Sample rate del proyecto {sr}, se esperaba 48000. " +
                                 "Cualquier otro valor obliga a remuestrear en tiempo real.");
            if (buf > 256)
                Debug.LogWarning($"[BuildAPK] DSP Buffer Size {buf} samples. Con Best Latency " +
                                 "(256) el presupuesto de latencia baja unos 6 ms.");
        }

        // LOS ASSETS PRECARGADOS DE XR. Es el defecto que ya se pago y el unico de esta lista
        // que no se ve en ningun interruptor: Unity mete aqui los ajustes de XR y de OpenXR, y
        // una corrida de batchmode SIN XR se los lleva de ProjectSettings.asset. El proyecto
        // sigue compilando y las pruebas siguen pasando; lo que se rompe es el APK, que arranca
        // en negro con el seguimiento de cabeza funcionando.
        //
        // Se comprueba aqui porque aqui es donde muerde, y porque una prueba de EditMode no
        // puede verlo: corre EN batchmode, o sea con los ajustes ya pelados, y daria rojo
        // siempre. El build corre en el editor abierto, donde los ajustes estan intactos.
        var precargados = PlayerSettings.GetPreloadedAssets();
        int conXR = 0;
        if (precargados != null)
            foreach (var a in precargados)
                if (a != null && a.GetType().Name.Contains("XR")) conXR++;

        Exigir(conXR > 0,
               "ProjectSettings no precarga ningun asset de XR. El APK arrancaria en negro con "
               + "el seguimiento de cabeza respondiendo, que es lo que parece un cuelgue. Abre "
               + "el proyecto en el editor, deja que lo reescriba y comprueba el diff de "
               + "ProjectSettings.asset antes de commitear.");

        Exigir(!PlayerSettings.applicationIdentifier.Contains("UnityTechnologies")
               && !PlayerSettings.applicationIdentifier.Contains("template"),
               $"El package id sigue siendo el de la plantilla: " +
               $"'{PlayerSettings.applicationIdentifier}'.");

        if (!ok)
            Debug.LogError("[BuildAPK] Build detenido. Corrige lo de arriba y vuelve a intentarlo.");
        return ok;
    }
}
