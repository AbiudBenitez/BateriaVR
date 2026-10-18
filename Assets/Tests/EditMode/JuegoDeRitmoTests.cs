using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Invariantes del montaje del juego de ritmo.
///
/// Existen por un defecto real: el beatmap declaraba 79.98 BPM y el reloj tenía 80, mientras el
/// AudioSource se había quedado sin clip. Nada de eso da error — la escena arranca, el reloj
/// cuenta y las notas caen; solo que contra una música que no suena y a un tempo que se desvía
/// unos 5 ms cada 100 compases.
///
/// Configurar esto a mano son seis referencias y dos números que tienen que coincidir entre sí.
/// Estas pruebas comprueban lo que el ojo no ve al mirar el inspector.
public class JuegoDeRitmoTests
{
    const string Ruta = "Assets/Scenes/Cap04_Pad.unity";

    Scene escena;
    MusicalClock reloj;
    NoteSpawner spawner;
    Scoreboard marcador;

    [SetUp]
    public void Abrir()
    {
        if (!System.IO.File.Exists(Ruta)) Assert.Ignore($"No existe {Ruta}.");
        escena = EditorSceneManager.OpenScene(Ruta, OpenSceneMode.Additive);
        T Buscar<T>() where T : Object =>
            escena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true))
                  .FirstOrDefault();
        reloj = Buscar<MusicalClock>();
        spawner = Buscar<NoteSpawner>();
        marcador = Buscar<Scoreboard>();
    }

    [TearDown]
    public void Cerrar()
    {
        if (escena.IsValid()) EditorSceneManager.CloseScene(escena, true);
    }

    Beatmap ElBeatmap()
    {
        if (spawner == null) return null;
        return new SerializedObject(spawner).FindProperty("beatmap").objectReferenceValue as Beatmap;
    }

    [Test]
    public void ElRelojUsaElMismoTempoQueElBeatmap()
    {
        if (reloj == null || spawner == null) Assert.Ignore("Falta el montaje del juego.");
        var bm = ElBeatmap();
        if (bm == null) Assert.Ignore("El spawner no tiene beatmap asignado.");

        double delReloj = new SerializedObject(reloj).FindProperty("bpm").doubleValue;

        // Tolerancia cerrada A PROPÓSITO: redondear 79.98 a 80 desvía la rejilla unos 5 ms
        // cada 100 compases, suficiente para que el beatmap se despegue de la música.
        Assert.AreEqual(bm.bpm, delReloj, 0.001,
            $"El beatmap '{bm.name}' declara {bm.bpm} BPM y el reloj tiene {delReloj}. " +
            "Ejecuta 'Batería → Cablear juego de ritmo', que lo toma del beatmap.");
    }

    [Test]
    public void ElRelojUsaElMismoCompasQueElBeatmap()
    {
        if (reloj == null || spawner == null) Assert.Ignore("Falta el montaje del juego.");
        var bm = ElBeatmap();
        if (bm == null) Assert.Ignore("El spawner no tiene beatmap asignado.");

        int delReloj = new SerializedObject(reloj).FindProperty("pulsosPorCompas").intValue;
        Assert.AreEqual(bm.pulsosPorCompas, delReloj,
            "El compás del reloj no coincide con el del beatmap.");
    }

    [Test]
    public void SuenaLaPistaQueElBeatmapDeclara()
    {
        if (reloj == null) Assert.Ignore("Falta el montaje del juego.");
        var bm = ElBeatmap();
        if (bm == null || bm.pista == null) Assert.Ignore("El beatmap no declara pista.");

        var fuente = reloj.GetComponent<AudioSource>();
        Assert.IsNotNull(fuente, "El reloj no tiene AudioSource: no hay nada que reproducir.");
        Assert.IsNotNull(fuente.clip,
            "El AudioSource no tiene clip. El reloj contaría los beats y las notas caerían, " +
            "pero sobre silencio.");
        Assert.AreSame(bm.pista, fuente.clip,
            $"El AudioSource reproduce '{fuente.clip.name}' pero el beatmap fue escrito para " +
            $"'{bm.pista.name}'. Las notas no van a caer donde suena la música.");
    }

    [Test]
    public void LaMusicaNoArrancaSola()
    {
        if (reloj == null) Assert.Ignore("Falta el montaje del juego.");
        var fuente = reloj.GetComponent<AudioSource>();
        if (fuente == null) Assert.Ignore("Sin AudioSource.");

        Assert.IsFalse(fuente.playOnAwake,
            "Play On Awake está marcado. La canción se AGENDA con PlayScheduled para que el " +
            "reloj arranque en el mismo instante; si suena sola, el reloj queda desfasado " +
            "respecto del audio desde el primer compás.");
    }

    [Test]
    public void ElMarcadorEstaRegistradoEnElFanout()
    {
        if (marcador == null) Assert.Ignore("Falta el marcador.");
        var fanout = escena.GetRootGameObjects()
                           .SelectMany(g => g.GetComponentsInChildren<DrumHitFanout>(true))
                           .FirstOrDefault();
        Assert.IsNotNull(fanout, "No hay DrumHitFanout en la escena.");

        var arr = new SerializedObject(fanout).FindProperty("targets");
        bool esta = Enumerable.Range(0, arr.arraySize)
            .Any(i => arr.GetArrayElementAtIndex(i).objectReferenceValue == marcador);

        Assert.IsTrue(esta,
            "El Scoreboard no está en los targets del DrumHitFanout: los golpes se detectan " +
            "y se descartan en silencio, así que nada se puntúa. Es el defecto del 16-sep.");
    }

    /// El jugador no puede quedar hundido en el escenario.
    ///
    /// Pasó: el modelo de escenario trae su propia tarima con grosor, y colocarlo en y=0 dejó
    /// al jugador y al kit POR DEBAJO de su superficie. No da ningún error —la escena carga,
    /// todo funciona— pero se juega desde dentro del suelo.
    [Test]
    public void ElKitNoQuedaHundidoEnElEscenario()
    {
        var entorno = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Entorno");
        if (entorno == null) Assert.Ignore("No hay entorno en la escena.");

        var pads = escena.GetRootGameObjects()
                         .SelectMany(g => g.GetComponentsInChildren<DrumPad>(true))
                         .ToArray();
        if (pads.Length == 0) Assert.Ignore("No hay pads.");

        float padMasBajo = pads.Min(p => p.Center.y);

        // La superficie del escenario bajo el jugador, medida de las mallas.
        float superficie = float.NegativeInfinity;
        foreach (var mf in entorno.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            if (mf.name.Contains("Suelo")) continue;        // el plano base no cuenta
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 w = mf.transform.TransformPoint(v);
                if (w.x * w.x + w.z * w.z > 2.25f) continue;   // radio de 1.5 m
                if (w.y > superficie) superficie = w.y;
            }
        }
        if (float.IsNegativeInfinity(superficie)) Assert.Ignore("Sin geometría bajo el jugador.");

        Assert.Less(superficie, padMasBajo,
            $"La superficie del escenario llega a y={superficie:F3} y el pad más bajo está en " +
            $"y={padMasBajo:F3}: el kit queda hundido. Vuelve a ejecutar 'Batería → Entorno', " +
            "que mide la tarima y baja el escenario para que su superficie quede en y=0.");
    }

    /// Nada del entorno puede invadir el espacio donde se toca.
    ///
    /// Ha pasado dos veces: rocas a 2.6 m que quedaban encima de la batería, y montañas
    /// escaladas por su altura que extendían su faldón hasta el claro.
    ///
    /// SE MIRAN LOS VÉRTICES, NO LA CAJA ENVOLVENTE. La primera versión usaba `bounds` y
    /// acusaba a una escena que se veía perfecta: los modelos de montaña son teselas de
    /// terreno de 224 x 17 m —trece a uno—, así que su caja es casi toda base plana enterrada
    /// bajo el suelo e invisible. Una caja no dice si algo estorba; un vértice por encima del
    /// suelo y dentro del radio, sí.
    [Test]
    public void ElEntornoNoInvadeElEspacioDeJuego()
    {
        var entorno = escena.GetRootGameObjects().FirstOrDefault(g => g.name == "Entorno");
        if (entorno == null) Assert.Ignore("No hay entorno en la escena.");

        var pads = escena.GetRootGameObjects()
                         .SelectMany(g => g.GetComponentsInChildren<DrumPad>(true))
                         .ToArray();
        if (pads.Length == 0) Assert.Ignore("No hay pads.");

        float radioKit = 0f;
        foreach (var p in pads)
        {
            var h = p.Center; h.y = 0f;
            radioKit = Mathf.Max(radioKit, h.magnitude + p.Radius);
        }
        float libre = radioKit + 1.5f;

        const float AlturaTobillo = 0.30f;   // por debajo de esto no estorba a nadie
        const float AlturaCabeza = 2.50f;    // por encima tampoco: ahí pasan las nubes

        foreach (var mf in entorno.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            if (mf.name.Contains("Suelo")) continue;

            var t = mf.transform;
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 w = t.TransformPoint(v);
                if (w.y < AlturaTobillo || w.y > AlturaCabeza) continue;

                float dist = new Vector2(w.x, w.z).magnitude;
                Assert.GreaterOrEqual(dist, libre,
                    $"'{mf.name}' tiene geometría a {dist:F2} m del jugador y a {w.y:F2} m de " +
                    $"altura; el espacio libre son {libre:F2} m. Vuelve a ejecutar el " +
                    "constructor del entorno.");
            }
        }
    }
}
