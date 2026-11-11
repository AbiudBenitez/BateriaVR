using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Comprueba que la escena guardada está montada como el flujo espera.
///
/// POR QUÉ EXISTE. En un solo día, cinco pruebas en el visor se fueron en defectos de
/// cableado, no de diseño:
///
///   · Dos componentes arrancaban el tutorial a la vez, y el evento que el flujo esperaba se
///     perdía entre los dos.
///   · Los pads del menú no tenían ninguna geometría: el menú se encendía y no había nada
///     que ver.
///   · Los tamaños de texto corregidos en el código nunca llegaron a la escena, porque
///     cambiar un valor por defecto no toca los componentes ya serializados.
///   · Montar el tutorial reintroducía el andamio que el menú acababa de quitar.
///   · El array del detector acumulaba referencias a pads destruidos.
///
/// Las pruebas de EditMode que ya había no podían ver nada de esto: viven en la lógica, y
/// estos defectos viven en la escena. Cada uno costó compilar un APK, instalarlo, ponerse el
/// visor y volver. Esta clase los convierte en dos minutos de batchmode.
public class EscenaCompletaTests
{
    const string Ruta = "Assets/Scenes/Cap04_Pad.unity";

    Scene escena;
    GameObject[] raices;

    [SetUp]
    public void Abrir()
    {
        if (!System.IO.File.Exists(Ruta)) Assert.Ignore($"No existe {Ruta}.");
        escena = EditorSceneManager.OpenScene(Ruta, OpenSceneMode.Additive);
        raices = escena.GetRootGameObjects();
    }

    [TearDown]
    public void Cerrar()
    {
        if (escena.IsValid()) EditorSceneManager.CloseScene(escena, true);
    }

    T[] Buscar<T>() where T : Component
        => raices.SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

    // ---------------------------------------------------------------- andamios

    [Test]
    public void NoQuedanAndamiosEnLaEscena()
    {
        Assert.IsEmpty(Buscar<ArranqueDePrueba>(),
            "ArranqueDePrueba arranca el juego en su Start, y FlujoApp tambien. Con los dos "
            + "puestos la cancion empieza encima del tutorial y lo hace invisible.");

        Assert.IsEmpty(Buscar<ArranqueTutorial>(),
            "ArranqueTutorial arranca el tutorial en su Start, y FlujoApp tambien. El orden "
            + "entre Start de componentes distintos es indefinido en Unity, asi que Comenzar() "
            + "se llama dos veces y el evento Terminado se pierde entre los dos guiones: el "
            + "tutorial corre entero y despues no pasa nada.");
    }

    // ---------------------------------------------------------------- flujo

    [Test]
    public void FlujoAppEstaCableadoPorCompleto()
    {
        var flujo = Buscar<FlujoApp>().FirstOrDefault();
        if (flujo == null) Assert.Ignore("Todavia no hay FlujoApp en la escena.");

        var so = new SerializedObject(flujo);
        string[] campos =
        {
            "kit", "menu", "tutorial", "menuPads", "spawner", "marcador", "panel",
            "cortinilla", "panelInfo", "padLibre", "lector",
            "catalogo", "kitPorCancion", "rotulo", "destello",
        };

        var vacios = campos.Where(c =>
        {
            var p = so.FindProperty(c);
            return p == null || p.objectReferenceValue == null;
        }).ToArray();

        Assert.IsEmpty(vacios,
            "FlujoApp tiene campos sin asignar: " + string.Join(", ", vacios) + ". El flujo se "
            + "quedaria a medias, y el aviso de Awake solo se ve arrancando en el visor. "
            + "Ejecuta 'Bateria -> Construir menu'.");

        // LA FILA ENTERA, SIN HUECOS. Una plaza en cero deja esa opcion sin ofrecer: en el menu
        // seria una pantalla con cuatro opciones de cinco, y nadie echa en falta lo que nunca
        // vio. Es la misma clase de defecto que los huecos del array de pads del tutorial, que
        // costaron una sesion entera porque el guardian media la longitud y no el contenido.
        var fila = so.FindProperty("fila");
        Assert.AreEqual(OpcionesDeMenu.Plazas, fila.arraySize,
            $"FlujoApp tiene {fila.arraySize} plazas de menu y la tabla ofrece "
            + $"{OpcionesDeMenu.Plazas}.");

        for (int i = 0; i < fila.arraySize; i++)
            Assert.IsNotNull(fila.GetArrayElementAtIndex(i).objectReferenceValue,
                $"La plaza {i} de la fila esta vacia.");
    }

    [Test]
    public void LaFilaDelMenuEstaEnOrdenDeIzquierdaADerecha()
    {
        var flujo = Buscar<FlujoApp>().FirstOrDefault();
        if (flujo == null) Assert.Ignore("Todavia no hay FlujoApp en la escena.");

        var fila = new SerializedObject(flujo).FindProperty("fila");
        if (fila.arraySize == 0) Assert.Ignore("La fila no esta cableada; lo dice otra prueba.");

        // EL ORDEN DEL ARRAY ES EL DE LA TABLA, Y LA TABLA SE LEE DE IZQUIERDA A DERECHA. Si el
        // array viniera en otro orden, cada pad mostraria la etiqueta del vecino y haria lo del
        // vecino: exactamente «le di a salir y me salio el de tocar», pero con cinco pads en vez
        // de tres. Nada en el editor lo delata: los cinco pads se ven bien puestos.
        float previo = float.NegativeInfinity;
        for (int i = 0; i < fila.arraySize; i++)
        {
            var pad = fila.GetArrayElementAtIndex(i).objectReferenceValue as PadDeMenu;
            if (pad == null) continue;

            float x = pad.transform.position.x;
            Assert.Greater(x, previo,
                $"La plaza {i} ('{pad.name}', x={x:F3}) no esta a la derecha de la anterior "
                + $"(x={previo:F3}). Ejecuta 'Bateria -> Construir menu'.");
            previo = x;
        }
    }

    [Test]
    public void TutorialRunnerEstaCableadoPorCompleto()
    {
        var runner = Buscar<TutorialRunner>().FirstOrDefault();
        if (runner == null) Assert.Ignore("Todavia no hay TutorialRunner en la escena.");

        var so = new SerializedObject(runner);
        // 'juego' queda fuera a proposito: apuntaba a ArranqueDePrueba, que ya no existe, y
        // SoltarElJuego lo comprueba antes de usarlo.
        string[] campos =
            { "demostrador", "padDeEnsayo", "destello", "fantasma", "rotulo", "lector" };

        var vacios = campos.Where(c =>
        {
            var p = so.FindProperty(c);
            return p == null || p.objectReferenceValue == null;
        }).ToArray();

        Assert.IsEmpty(vacios,
            "TutorialRunner tiene campos sin asignar: " + string.Join(", ", vacios) + ". El "
            + "tutorial arrancaria y no se veria nada, o moriria a mitad sin aviso. Ejecuta "
            + "'Bateria -> Montar tutorial'.");

        var pads = so.FindProperty("pads");
        Assert.Greater(pads.arraySize, 0,
            "TutorialRunner no tiene pads: el paso de recorrer el kit no podria completarse "
            + "nunca y el tutorial se quedaria atascado en el.");
    }

    [Test]
    public void ElLectorDelTutorialEsElHitReadoutQueYaExistia()
    {
        var runner = Buscar<TutorialRunner>().FirstOrDefault();
        if (runner == null) Assert.Ignore("Todavia no hay TutorialRunner en la escena.");

        var lector = new SerializedObject(runner).FindProperty("lector").objectReferenceValue
                     as GameObject;
        if (lector == null) Assert.Ignore("El lector no esta cableado; lo dice la otra prueba.");

        // EL OBJETO, NO UN TEXTO CUALQUIERA. El paso 4 enciende esto para ensenar que el sistema
        // distingue los tres niveles, y eso lo demuestra el HitReadout -pieza, intensidad y
        // velocidad-, no un TMP_Text suelto. Apuntar aqui al panel del marcador, que tambien es
        // texto y tambien esta cerca, dejaria el paso ensenando la puntuacion de la partida
        // anterior.
        Assert.IsNotNull(lector.GetComponent<HitReadout>(),
            $"El lector del tutorial apunta a '{lector.name}', que no lleva HitReadout. "
            + "Ejecuta 'Bateria -> Montar tutorial'.");

        // Y TIENE QUE QUEDAR ENCENDIDO EN LA ESCENA GUARDADA. El tutorial lo apaga al arrancar y
        // lo restaura al terminar: si se guardara apagado, restaurarlo seria apagarlo, y el
        // indicador que la demostracion del 21-sep usa no volveria a aparecer nunca.
        Assert.IsTrue(lector.activeSelf,
            $"'{lector.name}' esta apagado en la escena guardada. El tutorial restaura el estado "
            + "que encuentra, asi que apagado se queda apagado para siempre.");
    }

    // ---------------------------------------------------------------- menu

    /// Los pads de la fila: los que cuelgan de la raiz que FlujoApp conoce como 'menu'.
    PadDeMenu[] FilaDelMenu()
    {
        var flujo = Buscar<FlujoApp>().FirstOrDefault();
        var raiz = flujo != null
            ? new SerializedObject(flujo).FindProperty("menu").objectReferenceValue as GameObject
            : null;
        if (raiz == null) return new PadDeMenu[0];

        return Buscar<PadDeMenu>()
            .Where(p => p.transform.root == raiz.transform)
            .OrderBy(p => p.transform.position.x)
            .ToArray();
    }

    [Test]
    public void LaFilaTieneCincoOpcionesDistintas()
    {
        var opciones = FilaDelMenu();
        if (opciones.Length == 0) Assert.Ignore("Todavia no hay menu en la escena.");

        Assert.AreEqual(OpcionesDeMenu.Plazas, opciones.Length,
            $"La fila del menu tiene {opciones.Length} pads y la tabla ofrece "
            + $"{OpcionesDeMenu.Plazas} plazas. Ejecuta 'Bateria -> Construir menu'.");

        var acciones = opciones.Select(o => o.Accion).ToArray();
        Assert.AreEqual(acciones.Length, acciones.Distinct().Count(),
            "Dos opciones de la fila piden lo mismo: " + string.Join(", ", acciones));
    }

    [Test]
    public void ElPadDeSalidaDelModoLibreCuelgaDelKitYSeLlamaMENU()
    {
        var todos = Buscar<PadDeMenu>();
        if (todos.Length == 0) Assert.Ignore("Todavia no hay menu en la escena.");

        var fila = FilaDelMenu();
        var fuera = todos.Where(p => !fila.Contains(p)).ToArray();

        Assert.AreEqual(1, fuera.Length,
            "Esperaba exactamente un pad de menu fuera de la fila: el del modo libre. Hay "
            + string.Join(", ", fuera.Select(p => p.name)));

        var libre = fuera[0];

        // LA DECISION QUE NINGUN COMPILADOR DEFIENDE. KitLayoutTests agrupa los pads por
        // transform.root y compara solo dentro de cada grupo, porque hasta el modo libre el menu
        // y el kit nunca estaban encendidos a la vez. Colgado de la raiz del menu, este pad se
        // quedaria SIN comprobar contra las siete piezas y el solape apareceria en el visor.
        var piezas = PadsDelKit();
        if (piezas.Length > 0)
            Assert.AreEqual(piezas[0].transform.root, libre.transform.root,
                $"'{libre.name}' no cuelga de la raiz del kit, asi que ninguna prueba comprueba "
                + "que no se solape con las piezas.");

        // SE LLAMA MENU Y NO SALIR. Dos pads con la misma palabra y distinto efecto -uno cierra
        // la aplicacion, el otro vuelve al menu- es el defecto que ya se pago: «le di a salir y
        // me salio el de tocar».
        Assert.AreEqual("MENÚ", libre.Etiqueta);
        Assert.AreEqual(EstadoApp.Evento.PedirMenu, libre.Accion);

        Assert.IsFalse(libre.gameObject.activeSelf,
            "El pad del modo libre esta encendido en la escena guardada: saldria en el tutorial "
            + "y en la cancion, ofreciendo salir a mitad de pista.");
    }

    [Test]
    public void ElPadDelMenuEsMasPequenoQueElDelKitYElDelKitNoSeToco()
    {
        var fila = FilaDelMenu();
        if (fila.Length == 0) Assert.Ignore("Todavia no hay menu en la escena.");

        foreach (var o in fila)
        {
            var pad = o.GetComponent<DrumPad>();
            Assert.AreEqual(0.12f, pad.Radius, 1e-4f,
                $"'{o.name}' tiene radio {pad.Radius:F3}. Con cinco pads a 28 grados la cuerda "
                + "es 0.266 m, y con radio 0.15 harian falta 0.320: un golpe entre dos "
                + "disparara los dos.");
        }

        // Y EL DEL KIT SIGUE EN 0.15. PadVisual lo sincroniza con ArmDistance: cambiarlo mueve el
        // plano armado y obliga a remedir la latencia, que es la medida de exito 4 y la unica
        // ganada con margen. Esta prueba esta aqui porque el cambio del menu invita a tocar el
        // otro «para que vayan iguales».
        foreach (var p in PadsDelKit())
            Assert.AreEqual(0.15f, p.Radius, 1e-4f,
                $"'{p.name}' tiene radio {p.Radius:F3} y el del kit no se toca.");
    }

    [Test]
    public void LaPantallaDeInfoReferenciaTODOSLosArchivosDeAtribucion()
    {
        var panel = Buscar<PanelInfo>().FirstOrDefault();
        if (panel == null) Assert.Ignore("Todavia no hay PanelInfo en la escena.");

        var puestos = new SerializedObject(panel).FindProperty("atribuciones");
        var referenciados = Enumerable.Range(0, puestos.arraySize)
            .Select(i => puestos.GetArrayElementAtIndex(i).objectReferenceValue)
            .Where(o => o != null)
            .Select(o => AssetDatabase.GetAssetPath(o))
            .ToArray();

        // SE BARRE EL PROYECTO, no se compara contra una lista escrita aqui. El dia que entre un
        // paquete nuevo con su ATRIBUCION.txt, esta prueba lo pide; con una lista a mano, la
        // pantalla se quedaria incompleta y la prueba seguiria verde. Las licencias son
        // obligacion legal: una atribucion que falta es una infraccion, no una errata.
        var enElProyecto = AssetDatabase.FindAssets("ATRIBUCION", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith("ATRIBUCION.txt"))
            .ToArray();

        var faltan = enElProyecto.Where(p => !referenciados.Contains(p)).ToArray();
        Assert.IsEmpty(faltan,
            "La pantalla de informacion no referencia: " + string.Join(", ", faltan)
            + ". Ejecuta 'Bateria -> Construir menu'.");

        Assert.IsNotEmpty(panel.Componer(), "La pantalla de informacion saldria vacia.");
    }

    [Test]
    public void CadaOpcionDelMenuSeVeYSeLee()
    {
        var opciones = Buscar<PadDeMenu>();
        if (opciones.Length == 0) Assert.Ignore("Todavia no hay menu en la escena.");

        foreach (var o in opciones)
        {
            Assert.IsNotNull(o.GetComponentInChildren<MeshRenderer>(true),
                $"'{o.name}' no tiene malla: un DrumPad es solo logica -radio, normal y plano "
                + "armado- y sin geometria el menu se enciende y no hay nada que ver.");

            var rotulo = o.GetComponentInChildren<TMP_Text>(true);
            Assert.IsNotNull(rotulo, $"'{o.name}' no tiene rotulo: nadie sabria que opcion es.");
            Assert.IsNotEmpty(rotulo.text, $"El rotulo de '{o.name}' esta vacio.");
        }
    }

    [Test]
    public void LosPadsDelMenuSuenan()
    {
        var opciones = Buscar<PadDeMenu>();
        if (opciones.Length == 0) Assert.Ignore("Todavia no hay menu en la escena.");

        foreach (var o in opciones)
        {
            var pad = o.GetComponent<DrumPad>();
            Assert.IsNotNull(pad, $"'{o.name}' no tiene DrumPad.");
            Assert.IsNotNull(pad.Pieza,
                $"'{o.name}' no tiene pieza: DrumVoice no reproduciria nada y golpear la "
                + "opcion no daria ninguna senal de que registro.");
        }
    }

    [Test]
    public void ElMenuRecibeLosGolpes()
    {
        var menuPads = Buscar<MenuPads>().FirstOrDefault();
        if (menuPads == null) Assert.Ignore("Todavia no hay MenuPads en la escena.");

        var fanout = Buscar<DrumHitFanout>().FirstOrDefault();
        Assert.IsNotNull(fanout, "No hay DrumHitFanout en la escena.");

        var so = new SerializedObject(fanout);
        var targets = so.FindProperty("targets");
        bool esta = Enumerable.Range(0, targets.arraySize)
            .Any(i => targets.GetArrayElementAtIndex(i).objectReferenceValue == menuPads);

        Assert.IsTrue(esta,
            "MenuPads no esta en el array Targets del fanout: los golpes se detectarian y se "
            + "descartarian en silencio, y ninguna opcion del menu funcionaria.");
    }

    // ---------------------------------------------------------------- detector

    [Test]
    public void LosDetectoresNoLlevanReferenciasMuertas()
    {
        var trackers = Buscar<StickTracker>();
        if (trackers.Length == 0) Assert.Ignore("No hay StickTracker en la escena.");

        foreach (var t in trackers)
        {
            var so = new SerializedObject(t);
            var arr = so.FindProperty("pads");

            var valores = Enumerable.Range(0, arr.arraySize)
                .Select(i => arr.GetArrayElementAtIndex(i).objectReferenceValue)
                .ToArray();

            Assert.IsFalse(valores.Any(v => v == null),
                $"'{t.name}' lleva huecos en su array de pads. Al reconstruir el kit o el menu "
                + "se destruyen los pads anteriores y sus referencias se quedan: basura que "
                + "crece con cada reconstruccion.");

            Assert.AreEqual(valores.Length, valores.Distinct().Count(),
                $"'{t.name}' lleva pads repetidos en su array.");
        }
    }

    [Test]
    public void LosDetectoresConocenLosPadsDelMenu()
    {
        var opciones = Buscar<PadDeMenu>();
        var trackers = Buscar<StickTracker>();
        if (opciones.Length == 0 || trackers.Length == 0) Assert.Ignore("Escena incompleta.");

        foreach (var t in trackers)
        {
            var so = new SerializedObject(t);
            var arr = so.FindProperty("pads");
            var conocidos = Enumerable.Range(0, arr.arraySize)
                .Select(i => arr.GetArrayElementAtIndex(i).objectReferenceValue)
                .ToHashSet();

            var faltan = opciones
                .Select(o => o.GetComponent<DrumPad>())
                .Where(p => p != null && !conocidos.Contains(p))
                .Select(p => p.name)
                .ToArray();

            Assert.IsEmpty(faltan,
                $"'{t.name}' no conoce estos pads de menu: {string.Join(", ", faltan)}. Con esa "
                + "mano no se podrian elegir opciones, y el sintoma parece un menu que ignora "
                + "golpes al azar.");
        }
    }

    [Test]
    public void NingunArrayDePadsTieneHuecos()
    {
        // ESTA PRUEBA EXISTE POR UN DEFECTO QUE COSTO UNA SESION ENTERA. El array de pads del
        // TutorialRunner tenia diez ranuras con las tres ultimas en cero: el cableador recogia
        // todos los DrumPad de la escena -incluidos los del menu- y al reconstruir el menu
        // Unity dejaba esas referencias en cero CONSERVANDO el tamano.
        //
        // Comenzar() leia pads[i].NombrePieza y reventaba en la octava. La excepcion subia al
        // limite del mensaje de Unity, que la reporta por Debug.LogException, el unico canal
        // que en este visor no llega a ninguna parte: el tutorial moria sin rastro y el flujo
        // se quedaba sin salida.
        //
        // El guardian de Awake media pads.Length, que valia 10 y parecia correcto. Media el
        // continente en vez del contenido.
        foreach (var comp in new Component[]
                 { Buscar<TutorialRunner>().FirstOrDefault(),
                   Buscar<DestelloPad>().FirstOrDefault(),
                   Buscar<LimiteSeguro>().FirstOrDefault() })
        {
            if (comp == null) continue;

            var so = new SerializedObject(comp);
            var arr = so.FindProperty("pads");
            if (arr == null || !arr.isArray) continue;

            var huecos = Enumerable.Range(0, arr.arraySize)
                .Where(i => arr.GetArrayElementAtIndex(i).objectReferenceValue == null)
                .ToArray();

            Assert.IsEmpty(huecos,
                $"'{comp.GetType().Name}' tiene {huecos.Length} ranuras vacias en 'pads' "
                + $"(indices {string.Join(", ", huecos)}). Leer una lanza "
                + "NullReferenceException, y en el visor esa excepcion es invisible.");
        }
    }

    [Test]
    public void ElTutorialNoConoceLosPadsDelMenu()
    {
        var runner = Buscar<TutorialRunner>().FirstOrDefault();
        if (runner == null) Assert.Ignore("Todavia no hay TutorialRunner.");

        var so = new SerializedObject(runner);
        var arr = so.FindProperty("pads");

        var deMenu = Enumerable.Range(0, arr.arraySize)
            .Select(i => arr.GetArrayElementAtIndex(i).objectReferenceValue as DrumPad)
            .Where(p => p != null && p.GetComponent<PadDeMenu>() != null)
            .Select(p => p.name)
            .ToArray();

        Assert.IsEmpty(deMenu,
            "El tutorial conoce pads del menu: " + string.Join(", ", deMenu) + ". El paso de "
            + "recorrer el kit pediria golpearlos, y el flujo tiene el menu apagado durante el "
            + "tutorial: seria imposible de completar.");
    }

    // ---------------------------------------------------------------- textos

    [Test]
    public void LosTamanosDeTextoSonLosValidados()
    {
        // CAMBIAR UN VALOR POR DEFECTO EN C# NO CAMBIA LOS COMPONENTES YA SERIALIZADOS. La
        // escena conserva el valor de cuando el componente se anadio, asi que tres
        // correcciones seguidas del rotulo del tutorial no llegaron nunca y se pidieron tres
        // pruebas en el visor de cambios que no existian.
        //
        // Las cifras salen de medir sobre la escena: el Indicador de pad golpeado esta en
        // 0.200 de cuerpo renderizado y se valido en el visor como comodo de leer.
        Comprobar<JudgePopup>("tamano", 0.00556f,
            "los veredictos. Con el factor 36 de TMP da 0.200, el mismo cuerpo que el "
            + "Indicador. Estaba en 0.05, que da 1.8: nueve veces mas grande");

        Comprobar<RotuloTutorial>("tamano", 0.85f,
            "el rotulo del tutorial. Subio de 0.50 a 0.85 cuando paso de colgar del bombo al "
            + "sitio del marcador: de 0.50 m de los ojos a 0.87, o sea 1.7 veces mas lejos, y a "
            + "igual cuerpo el que esta lejos se ve menor. El 0.50 era el valor validado en el "
            + "visor, asi que el nuevo se escala desde ahi y no desde el default de la clase");

        // LA PANTALLA DE INFORMACION ESTABA EN 0.10 Y SE REPORTO COMO «MUY PEQUENO». Son letras
        // de 1 cm vistas a 1.2 m: la MITAD del cuerpo del Indicador, que es lo unico validado en
        // el visor, y ademas el panel esta MAS CERCA, donde a igual cuerpo se veria mas grande.
        //
        // De ese mismo numero salia la otra mitad del defecto. El rect se habia fijado a mano en
        // 1.2 m «porque salen unos 60 caracteres por linea»: con cuerpo 0.10 caben 240, asi que
        // nada se ajustaba y el bloque, alineado a la izquierda, se quedaba pegado al borde
        // izquierdo de un rect cuatro veces mas ancho que el texto. Ahora el ancho se calcula
        // desde el cuerpo -ver MedidaDeTexto-, asi que este numero es el unico que queda.
        Comprobar<PanelInfo>("cuerpo", 0.26f,
            "la pantalla de informacion. Es el cuerpo del que sale tambien el ancho de la "
            + "columna, asi que bajarlo encoge el panel entero y vuelve el defecto completo");
    }

    void Comprobar<T>(string campo, float esperado, string porque) where T : Component
    {
        foreach (var c in Buscar<T>())
        {
            var so = new SerializedObject(c);
            var p = so.FindProperty(campo);
            if (p == null) continue;

            Assert.AreEqual(esperado, p.floatValue, 0.0001f,
                $"'{c.name}' tiene {campo} = {p.floatValue} y deberia ser {esperado}: {porque}. "
                + "Cambiar el valor por defecto en el codigo NO arregla esto; lo escribe "
                + "'Bateria -> Montar tutorial'.");
        }
    }

    [Test]
    public void CadaPadDelKitTieneGeometriaDeBateria()
    {
        // Un pad sin PadVisual es un colisionador invisible: suena al golpearlo y no se ve.
        // Paso tres veces: ConstruirKit reutilizaba pads que habian sido botones del menu, y
        // esos traen un hijo Disco con su rotulo en vez de parche, aro y casco. Quitarles el
        // componente PadDeMenu no lo arregla, porque el texto cuelga del Disco.
        var sinGeometria = Object.FindObjectsByType<DrumPad>(FindObjectsInactive.Include,
                                                             FindObjectsSortMode.None)
            .Where(p => p.GetComponent<PadDeMenu>() == null)
            .Where(p => p.GetComponent<PadVisual>() == null)
            .Select(p => p.name);

        Assert.IsEmpty(sinGeometria.ToArray(),
            "Estos pads del kit no tienen PadVisual, asi que no tienen parche ni aro.");
    }

    [Test]
    public void NingunPadDelKitLlevaLaFormaDelMenu()
    {
        // El Disco con rotulo es la forma de un boton. En un pad del kit significa que se
        // reciclo un pad del menu, y el jugador ve la palabra SALIR escrita sobre un platillo.
        var conDisco = Object.FindObjectsByType<DrumPad>(FindObjectsInactive.Include,
                                                         FindObjectsSortMode.None)
            .Where(p => p.GetComponent<PadDeMenu>() == null)
            .Where(p => p.transform.Find("Disco") != null)
            .Select(p => p.name);

        Assert.IsEmpty(conDisco.ToArray(),
            "Estos pads del kit llevan un Disco de menu colgando.");
    }

    [Test]
    public void TodoConsumidorDePadsConoceElKitCompleto()
    {
        // ConstruirKit reparte las piezas entre los objetos pad, y en cada pasada el objeto
        // que era el crash puede quedarse con el bombo. Un consumidor que guarde una lista
        // vieja no apunta a nada roto —los objetos siguen vivos— pero le faltan piezas y le
        // sobran otras. Nada se ve mal hasta que una nota pide una pieza que su lista no
        // tiene.
        var delKit = PadsDelKit();
        Assert.IsNotEmpty(delKit, "No hay pads de kit en la escena.");

        var reclamos = new System.Collections.Generic.List<string>();

        foreach (var comp in Buscar<MonoBehaviour>())
        {
            if (comp == null) continue;

            var arr = new SerializedObject(comp).FindProperty("pads");
            if (arr == null || !arr.isArray) continue;
            if (arr.arrayElementType != "PPtr<$DrumPad>") continue;

            var tiene = Enumerable.Range(0, arr.arraySize)
                .Select(i => arr.GetArrayElementAtIndex(i).objectReferenceValue as DrumPad)
                .ToArray();

            if (tiene.Any(p => p == null))
                reclamos.Add($"{comp.GetType().Name}: tiene ranuras vacias");

            var faltan = delKit.Where(p => !tiene.Contains(p)).Select(p => p.name).ToArray();
            if (faltan.Length > 0)
                reclamos.Add($"{comp.GetType().Name}: le faltan {string.Join(", ", faltan)}");
        }

        Assert.IsEmpty(reclamos.ToArray(),
            "Estos componentes no conocen el kit entero. Pasa 'Bateria/Construir kit de 7 "
            + "piezas', que los recablea todos:\n  " + string.Join("\n  ", reclamos));
    }

    [Test]
    public void CadaNotaDelBeatmapTieneSuPad()
    {
        // La prueba que faltaba el 20-oct. El NoteSpawner resuelve el destino de cada nota
        // buscando el pad cuya Pieza coincide, y se habia quedado con cuatro pads sin el
        // bombo ni el hi-hat. En la pista real tres de cada cuatro notas son una de esas dos,
        // asi que la cancion corria casi sin indicador: ni la nota que cae ni el veredicto
        // sobre el pad, porque sin destino el veredicto se dibuja en el objeto del spawner.
        var spawner = Object.FindAnyObjectByType<NoteSpawner>(FindObjectsInactive.Include);
        Assert.IsNotNull(spawner, "No hay NoteSpawner en la escena.");

        var so = new SerializedObject(spawner);
        var bm = so.FindProperty("beatmap").objectReferenceValue as Beatmap;
        Assert.IsNotNull(bm, "El NoteSpawner no tiene beatmap.");

        var arr = so.FindProperty("pads");
        var piezasConPad = Enumerable.Range(0, arr.arraySize)
            .Select(i => arr.GetArrayElementAtIndex(i).objectReferenceValue as DrumPad)
            .Where(p => p != null)
            .Select(p => p.Pieza)
            .ToArray();

        var huerfanas = bm.NotasOrdenadas()
            .Select(n => n.pieza)
            .Distinct()
            .Where(pieza => pieza == null || !piezasConPad.Contains(pieza))
            .Select(pieza => pieza != null ? pieza.name : "(nota sin pieza)")
            .ToArray();

        Assert.IsEmpty(huerfanas,
            $"El beatmap '{bm.name}' pide piezas que ningun pad del spawner declara: "
            + string.Join(", ", huerfanas) + ". Esas notas no aparecen.");
    }

    [Test]
    public void ElAroDeNotaEstaCableadoAlMarcador()
    {
        // El aro no se juzga a si mismo: el marcador le pasa el veredicto. Si este campo
        // queda vacio, el aro cuenta atras perfectamente y JAMAS se pinta de ningun color,
        // que es medio componente funcionando y ninguna prueba de codigo enterandose.
        var aros = Object.FindAnyObjectByType<AroDeNota>(FindObjectsInactive.Include);
        Assert.IsNotNull(aros, "No hay AroDeNota en la escena. Pasa 'Cablear juego de ritmo'.");

        Assert.IsNotNull(new SerializedObject(aros).FindProperty("spawner").objectReferenceValue,
            "El AroDeNota no tiene NoteSpawner: no sabria cuando empezar ninguna cuenta.");

        var marcador = Object.FindAnyObjectByType<Scoreboard>(FindObjectsInactive.Include);
        Assert.IsNotNull(marcador, "No hay Scoreboard en la escena.");
        Assert.AreSame(aros,
            new SerializedObject(marcador).FindProperty("aros").objectReferenceValue,
            "El Scoreboard no apunta al AroDeNota, asi que el veredicto no llega al borde.");
    }

    [Test]
    public void ElAfinadoDelAroLlegoALaEscena()
    {
        // LA PRUEBA QUE FALTABA, Y QUE COSTO UNA SESION CON EL VISOR PUESTO.
        //
        // El aro se rediseno para cerrarse HACIA DENTRO en 0.60 s. La escena conservo los
        // numeros de la version anterior -2.6 radios hacia fuera y anticipacion 0- porque
        // cambiar un valor por defecto en C# NO toca un componente ya serializado. En el visor
        // el aro recorria sus doce centimetros en cincuenta milisegundos.
        //
        // Es el mismo defecto que ya costo los tamanos de texto, y la cabecera de esta clase
        // ya lo tenia escrito. Un valor afinado que vive solo en el inicializador de un campo
        // es un valor que nadie garantiza.
        var aros = Object.FindAnyObjectByType<AroDeNota>(FindObjectsInactive.Include);
        Assert.IsNotNull(aros, "No hay AroDeNota en la escena.");

        var so = new SerializedObject(aros);

        void Igual(string campo, float esperado)
        {
            var p = so.FindProperty(campo);
            Assert.IsNotNull(p, $"El campo '{campo}' ya no existe en AroDeNota.");
            Assert.AreEqual(esperado, p.floatValue, 1e-4f,
                $"'{campo}' en la escena vale {p.floatValue} y el codigo decidio {esperado}. "
                + "Pasa 'Bateria/Cablear juego de ritmo', que escribe el afinado.");
        }

        Igual("radioInicial",         AroDeNota.Afinado.RadioInicial);
        Igual("radioFinal",           AroDeNota.Afinado.RadioFinal);
        Igual("radioVeredicto",       AroDeNota.Afinado.RadioVeredicto);
        Igual("anticipacionSegundos", AroDeNota.Afinado.Anticipacion);
        Igual("alfaInicial",          AroDeNota.Afinado.AlfaInicial);
        Igual("alfaFinal",            AroDeNota.Afinado.AlfaFinal);
        Igual("duracionVeredicto",    AroDeNota.Afinado.DuracionVeredicto);
        Igual("duracionMiss",         AroDeNota.Afinado.DuracionMiss);
        Igual("picoPerfect",          AroDeNota.Afinado.PicoPerfect);
        Igual("picoGood",             AroDeNota.Afinado.PicoGood);
        Igual("picoMiss",             AroDeNota.Afinado.PicoMiss);
        Igual("grosor",               AroDeNota.Afinado.Grosor);

        var capas = so.FindProperty("capasPorPad");
        Assert.IsNotNull(capas, "El campo 'capasPorPad' ya no existe en AroDeNota.");
        Assert.AreEqual(AroDeNota.Afinado.Capas, capas.intValue,
            "Sin capas suficientes la segunda de dos notas seguidas no se dibuja, y el bombo "
            + "de 04_Rock_120 dobla a 250 ms.");
    }

    [Test]
    public void ElAfinadoDelAvisoPerifericoLlegoALaEscena()
    {
        var aviso = Object.FindAnyObjectByType<AvisoPeriferico>(FindObjectsInactive.Include);
        Assert.IsNotNull(aviso, "No hay AvisoPeriferico en la escena.");

        var so = new SerializedObject(aviso);

        void Igual(string campo, float esperado)
        {
            var p = so.FindProperty(campo);
            Assert.IsNotNull(p, $"El campo '{campo}' ya no existe en AvisoPeriferico.");
            Assert.AreEqual(esperado, p.floatValue, 1e-4f,
                $"'{campo}' en la escena vale {p.floatValue} y el codigo decidio {esperado}. "
                + "Pasa 'Bateria/Cablear juego de ritmo'.");
        }

        Igual("gradosEnciende",       AvisoPeriferico.Afinado.GradosEnciende);
        Igual("gradosApaga",          AvisoPeriferico.Afinado.GradosApaga);
        Igual("anticipacionSegundos", AvisoPeriferico.Afinado.Anticipacion);
        Igual("alfaMaximo",           AvisoPeriferico.Afinado.AlfaMaximo);
        Igual("subidaSegundos",       AvisoPeriferico.Afinado.Subida);
        Igual("bajadaSegundos",       AvisoPeriferico.Afinado.Bajada);
        Igual("minimoEncendido",      AvisoPeriferico.Afinado.MinimoEncendido);
        Igual("esperaEntreLados",     AvisoPeriferico.Afinado.EsperaEntreLados);

        // La histeresis tiene que existir. Si los umbrales se cruzaran, el aviso titilaria
        // exactamente en el caso que viene a evitar.
        Assert.Less(AvisoPeriferico.Afinado.GradosApaga, AvisoPeriferico.Afinado.GradosEnciende,
            "Sin histeresis el aviso titila en el umbral.");
    }

    [Test]
    public void ElAroNoCreceHaciaFueraNiPisaAlVecino()
    {
        // Las dos piezas mas juntas del kit estan a 0.3253 m entre centros, o sea 2.5 cm entre
        // bordes: un aro que creciera por fuera pasando de 1.17 radios pisaria al vecino, y
        // dos aros contiguos se cruzarian. No es cuestion de gusto, es la distancia que hay.
        var delKit = PadsDelKit();
        Assert.IsNotEmpty(delKit, "No hay pads de kit en la escena.");

        float masJuntos = float.MaxValue;
        string par = "";
        for (int i = 0; i < delKit.Length; i++)
            for (int j = i + 1; j < delKit.Length; j++)
            {
                float d = Vector3.Distance(delKit[i].Center, delKit[j].Center);
                if (d >= masJuntos) continue;
                masJuntos = d;
                par = $"{delKit[i].name}/{delKit[j].name}";
            }

        float radio = delKit[0].Radius;
        float techo = (masJuntos - radio) / radio;
        float maximo = Mathf.Max(AroDeNota.Afinado.RadioInicial,
                                 AroDeNota.Afinado.RadioVeredicto);

        Assert.LessOrEqual(maximo, techo,
            $"El aro llega a {maximo:F2} radios y el techo es {techo:F2}: el par mas junto es "
            + $"{par}, a {masJuntos:F4} m entre centros. Por encima del techo el aro pisa la "
            + "piel del pad vecino y dos aros contiguos se cruzan.");
    }

    [Test]
    public void ElMarcadorSeApagaFueraDeTocando()
    {
        // FlujoApp ya tenia la linea escrita y corriendo; el campo estaba en cero, asi que el
        // marcador seguia visible durante el menu y el tutorial. Una intencion declarada y sin
        // cablear no se nota en ninguna prueba de codigo, solo en el visor.
        var flujo = Object.FindAnyObjectByType<FlujoApp>(FindObjectsInactive.Include);
        Assert.IsNotNull(flujo, "No hay FlujoApp en la escena.");

        var visible = new SerializedObject(flujo).FindProperty("marcadorVisible")
                                                 .objectReferenceValue as GameObject;
        Assert.IsNotNull(visible,
            "FlujoApp.marcadorVisible esta sin cablear: el marcador no se apagara nunca.");

        // Y NO PUEDE SER EL OBJETO DEL SCOREBOARD. Ese lleva AudioSource, MusicalClock,
        // NoteSpawner y JudgePopup: apagarlo impide que la cancion arranque, y el sintoma
        // -"TOCAR no hace nada"- no se parece en nada a la causa.
        Assert.IsNull(visible.GetComponent<NoteSpawner>(),
            $"'{visible.name}' lleva el NoteSpawner. Apagarlo deja el juego sin arrancar: hay "
            + "que apagar el panel del texto, no el objeto que lo contiene todo.");
        Assert.IsNull(visible.GetComponent<MusicalClock>(), $"'{visible.name}' lleva el reloj.");
    }

    [Test]
    public void ElRotuloDelTutorialTieneAncla()
    {
        // Sin ancla cae en el origen, a ras de suelo, y Colocar() no se queja.
        var rotulo = Object.FindAnyObjectByType<RotuloTutorial>(FindObjectsInactive.Include);
        Assert.IsNotNull(rotulo, "No hay RotuloTutorial en la escena.");

        var ancla = new SerializedObject(rotulo).FindProperty("ancla").objectReferenceValue;
        Assert.IsNotNull(ancla, "El rotulo del tutorial no tiene ancla.");
    }

    [Test]
    public void ElCatalogoDeLaEscenaTienePistas()
    {
        var flujo = Buscar<FlujoApp>().FirstOrDefault();
        if (flujo == null) Assert.Ignore("Todavia no hay FlujoApp en la escena.");

        var catalogo = new SerializedObject(flujo).FindProperty("catalogo").objectReferenceValue
                       as Catalogo;
        if (catalogo == null) Assert.Ignore("El catalogo no esta cableado; lo dice otra prueba.");

        Assert.Greater(catalogo.Cuantas, 0,
            "El catalogo esta vacio: el selector no ofreceria ninguna pista y TOCAR caeria en la "
            + "de reserva del spawner. Ejecuta 'Bateria -> Importar pistas de practica'.");

        // LOS ROTULOS TIENEN QUE SER DISTINTOS. Salen del nombre del asset, asi que dos pistas
        // mal nombradas darian dos pads identicos con canciones distintas: «le di a salir y me
        // salio el de tocar» en el selector.
        var etiquetas = Enumerable.Range(0, catalogo.Cuantas)
            .Select(i => catalogo.Etiqueta(i)).ToArray();
        Assert.AreEqual(etiquetas.Length, etiquetas.Distinct().Count(),
            "Dos pistas dan el mismo rotulo: " + string.Join(", ", etiquetas));

        foreach (var etiqueta in etiquetas)
            Assert.IsNotEmpty(etiqueta, "Una pista no tiene rotulo y su pad saldria en blanco.");

        // LOS RITMOS Y SUS VELOCIDADES TIENEN QUE CABER EN LAS DOS PANTALLAS. Con doce pistas
        // en cuatro ritmos de tres, caben de sobra; con una pista mal nombrada, su ritmo saldria
        // suelto y podrian pasar de cuatro, y entonces el selector dejaria una fuera sin decirlo.
        var ritmos = catalogo.Ritmos();
        Assert.LessOrEqual(ritmos.Length, OpcionesDeMenu.OpcionesQueCaben,
            $"Hay {ritmos.Length} ritmos y en la pantalla caben "
            + $"{OpcionesDeMenu.OpcionesQueCaben}: " + string.Join(", ", ritmos));

        foreach (var ritmo in ritmos)
        {
            var velocidades = catalogo.PistasDelRitmo(ritmo);
            Assert.LessOrEqual(velocidades.Length, OpcionesDeMenu.OpcionesQueCaben,
                $"El ritmo {ritmo} tiene {velocidades.Length} velocidades.");

            // DOS PISTAS DEL MISMO RITMO CON EL MISMO BPM son dos pads que dicen lo mismo y
            // suenan igual: pasa si alguien duplica un archivo o renombra a medias.
            var bpms = velocidades.Select(i => catalogo.Pista(i).bpm).ToArray();
            Assert.AreEqual(bpms.Length, bpms.Distinct().Count(),
                $"El ritmo {ritmo} repite un tempo: " + string.Join(", ", bpms));
        }

        // Y CADA PISTA TIENE QUE PEDIR PIEZAS QUE EXISTAN EN EL KIT. PiezasUsadas se queja con el
        // nombre si no, asi que esto convierte un beatmap roto en rojo aqui en vez de en una nota
        // sin pad al que viajar en el visor.
        for (int i = 0; i < catalogo.Cuantas; i++)
        {
            var pista = catalogo.Pista(i);
            Assert.IsNotNull(pista, $"La pista {i} del catalogo es nula.");
            Assert.DoesNotThrow(() => pista.PiezasUsadas(),
                $"La pista '{pista.name}' nombra una pieza que no es del kit.");
        }
    }

    // ---------------------------------------------------------------- cortinilla
    [Test]
    public void LaCortinillaEstaCableada()
    {
        var c = Object.FindAnyObjectByType<Cortinilla>(FindObjectsInactive.Include);
        Assert.IsNotNull(c, "No hay Cortinilla en la escena. Pasa 'Bateria -> Cablear cortinilla'.");

        var so = new SerializedObject(c);
        Assert.IsNotNull(so.FindProperty("camara").objectReferenceValue,
            "La cortinilla no tiene camara. Cuelga de ella: sin camara no se construye y la "
            + "aplicacion arranca sin bienvenida, pero tambien sin aviso que llegue al visor.");

        Assert.IsNotNull(so.FindProperty("material").objectReferenceValue,
            "La cortinilla no tiene material. Sin el cae en Shader.Find, que encuentra el shader "
            + "en el editor y devuelve null en el APK: funcionaria aqui y no alla.");
    }

    [Test]
    public void LaCortinillaUsaElShaderQueSABETapar()
    {
        // ESTA PRUEBA EXISTE POR UN DEFECTO QUE YA OCURRIO. El material se montaba sobre
        // "Universal Render Pipeline/Unlit" y se le ponia _ZTest = Always por codigo. Ese shader
        // NO TIENE _ZTest: la asignacion se perdio sin una queja y el material salio sometido a
        // la prueba de profundidad. Tapaba el bosque y el kit, que estan lejos, y NO habria
        // tapado la baqueta ni el rotulo, que caen mas cerca que la esfera.
        //
        // El sintoma solo se veria con el visor puesto, y seria "la despedida tiene cosas
        // flotando encima del negro". Mirar el material no lo delata: la propiedad simplemente
        // no esta en la lista, y una lista a la que le falta algo se lee igual de bien.
        var c = Object.FindAnyObjectByType<Cortinilla>(FindObjectsInactive.Include);
        if (c == null) Assert.Ignore("Todavia no hay Cortinilla en la escena.");

        var mat = new SerializedObject(c).FindProperty("material").objectReferenceValue as Material;
        if (mat == null) Assert.Ignore("La cortinilla no tiene material; lo dice otra prueba.");

        Assert.AreEqual("Bateria/Cortinilla", mat.shader.name,
            $"El material de la cortinilla usa '{mat.shader.name}'. Los tres ajustes que la hacen "
            + "tapar -ZTest Always, ZWrite Off, Cull Off- van ESCRITOS en Bateria/Cortinilla "
            + "porque en un material se pueden perder: el de URP ni siquiera tiene _ZTest. "
            + "Vuelve a pasar 'Bateria -> Cablear cortinilla'.");
    }

    [Test]
    public void ElTextoDeLaCortinillaCaeDentroDeLaEsfera()
    {
        var c = Object.FindAnyObjectByType<Cortinilla>(FindObjectsInactive.Include);
        if (c == null) Assert.Ignore("Todavia no hay Cortinilla en la escena.");

        var so = new SerializedObject(c);
        float radio = so.FindProperty("radio").floatValue;
        float texto = so.FindProperty("distanciaDelTexto").floatValue;

        Assert.Less(texto, radio,
            $"El texto esta a {texto:F2} m y la esfera tiene radio {radio:F2}. Fuera de la "
            + "esfera queda expuesto a la prueba de profundidad de TextMeshPro, y la despedida "
            + "se recortaria contra cualquier cosa que cayera entre los dos. Awake lo corrige "
            + "con aviso a la traza, pero la escena no deberia guardarse asi.");

        // El plano cercano de la camara del visor: lo que caiga por delante no se dibuja.
        Assert.Greater(texto, 0.15f,
            $"El texto a {texto:F2} m queda demasiado pegado a los ojos: a esa distancia una "
            + "frase de dos palabras no entra en el campo de vision.");
    }

    /// Los pads que son piezas de bateria: con geometria y sin ser botones del menu.
    static DrumPad[] PadsDelKit()
        => Object.FindObjectsByType<DrumPad>(FindObjectsInactive.Include,
                                             FindObjectsSortMode.None)
            .Where(p => p.GetComponent<PadDeMenu>() == null)
            .Where(p => p.GetComponent<PadVisual>() != null)
            .ToArray();
}
