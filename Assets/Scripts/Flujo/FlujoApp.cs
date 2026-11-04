using UnityEngine;

/// Conduce la aplicación: tutorial, menú, partida y resultados.
///
/// TODO OCURRE EN UNA SOLA ESCENA. Cargar una escena en realidad virtual tarda segundos, mete
/// un vacío negro de por medio y destruye el reloj de audio: el MusicalClock y las fuentes
/// agendadas se pierden con ella, y todo el juego de ritmo está construido sobre ese reloj.
/// Los estados encienden y apagan grupos de objetos.
///
/// Este es el ÚNICO componente que sabe en qué estado está la aplicación. Las reglas de
/// transición viven en EstadoApp, que se prueba sin escena.
public sealed class FlujoApp : MonoBehaviour
{
    [Header("Grupos que se encienden y apagan")]
    [SerializeField, Tooltip("Los pads del kit.")] GameObject kit;
    [SerializeField, Tooltip("Los pads del menú.")] GameObject menu;

    [SerializeField, Tooltip("El panel del marcador y el indicador de pad. Solo tienen sentido " +
                             "mientras se toca: en el menú o en el tutorial son ruido visual " +
                             "que compite con lo que hay que mirar.")]
    GameObject marcadorVisible;

    // NO HAY GRUPO DE NOTAS, a propósito. El spawner ya las gestiona: nacen apagadas en Awake
    // y solo se encienden al salir a volar. Un grupo aparte no haría falta, y el primer
    // cableado lo apuntó al MISMO objeto que lleva el NoteSpawner: apagarlo durante el menú
    // habría apagado el spawner, y TOCAR no habría podido arrancar la canción.

    [Header("Piezas")]
    [SerializeField] TutorialRunner tutorial;
    [SerializeField] MenuPads menuPads;
    [SerializeField] NoteSpawner spawner;
    [SerializeField] Scoreboard marcador;
    [SerializeField] PanelResultados panel;

    [SerializeField, Tooltip("La pantalla en negro de la bienvenida y de la despedida. Si falta, " +
                             "la aplicación arranca y termina de golpe: funciona, pero no tiene " +
                             "principio ni final.")]
    Cortinilla cortinilla;

    [Header("Pads que cambian de papel en resultados")]
    [SerializeField, Tooltip("El pad que en el menú dice TUTORIAL y en resultados OTRA VEZ.")]
    PadDeMenu padIzquierdo;

    [SerializeField, Tooltip("El pad que en el menú dice SALIR y en resultados MENÚ.")]
    PadDeMenu padDerecho;

    [SerializeField, Tooltip("El pad central, que solo tiene sentido en el menú.")]
    PadDeMenu padCentral;

    EstadoApp.Estado estado;

    /// Si el tutorial ya se vio. Se lee UNA VEZ, en Start, porque es la marca en disco y leerla
    /// otra vez al salir de la bienvenida la daría por buena justo despues de que el tutorial la
    /// escribiera.
    bool tutorialVisto;

    /// Si la salida ya volcó. Evita el segundo archivo de traza por sesión: ver OnApplicationQuit.
    bool volcadoEnLaSalida;

    void Awake()
    {
        Exigir(kit, "kit");
        Exigir(menu, "menu");
        Exigir(tutorial, "tutorial");
        Exigir(menuPads, "menuPads");
        Exigir(spawner, "spawner");
        Exigir(marcador, "marcador");
        Exigir(panel, "panel");
        Exigir(cortinilla, "cortinilla");
    }

    void Exigir(Object obj, string nombre)
    {
        if (obj == null)
            Debug.LogError($"[FlujoApp] '{name}' no tiene {nombre}: el flujo se quedaria a " +
                           "medias sin ningun aviso al ocurrir.", this);
    }

    void Start()
    {
        if (menuPads != null) menuPads.Pedido += AlPedir;
        if (tutorial != null) tutorial.Terminado += AlTerminarTutorial;

        tutorialVisto = System.IO.File.Exists(ArranqueTutorial.RutaDeLaMarca);

        // SIEMPRE SE ENTRA POR LA BIENVENIDA, se haya visto el tutorial o no. A dónde se va
        // después lo decide EstadoApp.Arranque cuando la cortinilla acaba de abrirse.
        Entrar(EstadoApp.Estado.Bienvenida);
    }

    void OnDestroy()
    {
        if (menuPads != null) menuPads.Pedido -= AlPedir;
        if (tutorial != null) tutorial.Terminado -= AlTerminarTutorial;
    }

    void Update()
    {
        if (estado != EstadoApp.Estado.Tocando) return;
        if (spawner != null && spawner.Terminado)
            Disparar(EstadoApp.Evento.CancionTerminada);
    }

    void AlPedir(EstadoApp.Evento evento)
    {
        Traza.Anota($"menu pide {evento}");
        Disparar(evento);
    }

    void AlTerminarTutorial()
    {
        Traza.Anota("el tutorial avisa de que termino");
        Disparar(EstadoApp.Evento.TutorialTerminado);
    }

    void OnApplicationPause(bool pausada) { if (pausada) Traza.Volcar(); }

    /// SOLO SI LA SALIDA NO VOLCÓ YA. `Traza.Volcar` escribe un archivo con la fecha en el
    /// nombre, así que llamarlo dos veces en una sesión deja dos trazas y la de antes es un
    /// subconjunto de la otra: quien las saca con `scripts/quest.sh pull` tiene que adivinar
    /// cuál mirar. El precio es perder los 2.3 s de anotaciones de la cortinilla, que no dicen
    /// nada que no se sepa.
    void OnApplicationQuit()
    {
        if (!volcadoEnLaSalida) Traza.Volcar();
    }

    void Disparar(EstadoApp.Evento evento)
    {
        var siguiente = EstadoApp.Siguiente(estado, evento);
        if (siguiente == estado)
        {
            Traza.Anota($"{evento} no aplica estando en {estado}");
            return;
        }
        Entrar(siguiente);
    }

    void Entrar(EstadoApp.Estado nuevo)
    {
        estado = nuevo;
        Traza.Anota($"estado -> {estado}");

        bool enMenu = estado == EstadoApp.Estado.Menu;
        bool enResultados = estado == EstadoApp.Estado.Resultados;

        if (kit != null)   kit.SetActive(estado == EstadoApp.Estado.Tutorial ||
                                         estado == EstadoApp.Estado.Tocando);
        if (menu != null)  menu.SetActive(enMenu || enResultados);
        if (panel != null) panel.Mostrar(false);
        if (marcadorVisible != null)
            marcadorVisible.SetActive(estado == EstadoApp.Estado.Tocando);

        if (enMenu || enResultados) ReasignarPads(enResultados);

        switch (estado)
        {
            case EstadoApp.Estado.Tutorial:
                if (tutorial != null) tutorial.Comenzar();
                break;

            case EstadoApp.Estado.Tocando:
                if (marcador != null) marcador.Reiniciar();
                if (spawner != null) spawner.Comenzar();
                break;

            case EstadoApp.Estado.Resultados:
                MostrarResultados();
                break;

            case EstadoApp.Estado.Bienvenida:
                if (cortinilla != null) cortinilla.Abrir(AlAbrirseLaCortinilla);
                else AlAbrirseLaCortinilla();
                break;

            case EstadoApp.Estado.Saliendo:
                Despedirse();
                break;
        }
    }

    /// Los pads de resultados son los mismos del menú con otra etiqueta.
    ///
    /// Construir tres más para dos opciones sería geometría duplicada que habría que mantener
    /// cuadrada a mano, y un par de pads extra en el espacio donde el jugador mueve las
    /// baquetas.
    void ReasignarPads(bool enResultados)
    {
        if (padIzquierdo != null)
            padIzquierdo.Reasignar(
                enResultados ? EstadoApp.Evento.PedirOtraVez : EstadoApp.Evento.PedirTutorial,
                enResultados ? "OTRA VEZ" : "TUTORIAL");

        if (padDerecho != null)
            padDerecho.Reasignar(
                enResultados ? EstadoApp.Evento.PedirMenu : EstadoApp.Evento.PedirSalir,
                enResultados ? "MENÚ" : "SALIR");

        // El central no tiene papel en resultados: se apaga para no ofrecer una opción muda.
        if (padCentral != null) padCentral.gameObject.SetActive(!enResultados);
    }

    void MostrarResultados()
    {
        if (panel == null || marcador == null) return;

        int acertadas = marcador.Perfect + marcador.Good;
        int totales = acertadas + marcador.Miss;
        panel.Pintar(acertadas, totales, marcador.PrecisionMs, marcador.ConstanciaMs);
    }

    /// La bienvenida terminó: aquí se decide si se va al tutorial o al menú.
    ///
    /// LA ÚNICA REGLA QUE DEPENDE DE ALGO EXTERNO SIGUE VIVIENDO EN `EstadoApp.Arranque`, y la
    /// tabla de transiciones se queda siendo datos. Por eso `Bienvenida` sale por dos eventos
    /// distintos y no por uno: un evento «PedirLoQueToque» habría metido el disco duro en la
    /// tabla, que es justo lo que se puede probar sin escena.
    void AlAbrirseLaCortinilla()
    {
        bool alTutorial = EstadoApp.Arranque(tutorialVisto) == EstadoApp.Estado.Tutorial;
        Disparar(alTutorial ? EstadoApp.Evento.PedirTutorial : EstadoApp.Evento.PedirMenu);
    }

    /// La despedida: primero se guarda, después se funde.
    ///
    /// EL ORDEN ES EL PUNTO. Entre este fotograma y el `Quit()` hay 2.3 s en los que Android
    /// puede matar el proceso, y sería en la salida limpia —la que más veces va a ocurrir en
    /// QT.8— donde se perdería el registro. `TutorialRunner` y `Traza` escribían en
    /// `OnApplicationQuit`, que con la cortinilla de por medio llega demasiado tarde.
    void Despedirse()
    {
        volcadoEnLaSalida = true;
        if (tutorial != null) tutorial.VolcarAhora();
        Traza.Anota("saliendo: vuelco antes de fundir");
        Traza.Volcar();

        if (cortinilla != null) cortinilla.Cerrar(Salir);
        else Salir();
    }

    static void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
