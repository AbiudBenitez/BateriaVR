using System.Collections;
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

    [SerializeField, Tooltip("La pantalla de información. Es la obligación de la licencia.")]
    PanelInfo panelInfo;

    [SerializeField, Tooltip("Las pistas que se pueden tocar. Lo rellena el importador: ver " +
                             "Catalogo. Sin él, TOCAR sigue funcionando con la pista de reserva " +
                             "que el spawner lleve en el inspector.")]
    Catalogo catalogo;

    [SerializeField, Tooltip("Quien deja en el kit solo las piezas de la canción. Sin él la " +
                             "canción sale con las siete puestas, que es como funcionaba antes.")]
    KitPorCancion kitPorCancion;

    [SerializeField, Tooltip("El rótulo del tutorial. SE REUSA A PROPÓSITO para avisar de dónde " +
                             "está la salida del modo libre: es el sitio donde el jugador ya " +
                             "aprendió a leer instrucciones durante el tutorial, así que un " +
                             "aviso en otro lado tendría que enseñarse aparte.")]
    RotuloTutorial rotulo;

    [SerializeField, Tooltip("El destello que marca un pad con un pulso que no se apaga. En el " +
                             "modo libre marca la salida.")]
    DestelloPad destello;

    [SerializeField, Tooltip("El pad MENÚ del modo libre. CUELGA DE LA RAÍZ DEL KIT, no de la " +
                             "del menú: KitLayoutTests agrupa los pads por transform.root, y el " +
                             "modo libre es el primer estado donde un pad de menú coexiste con " +
                             "el kit. Colgado del menú se quedaría sin comprobar y el solape " +
                             "aparecería en el visor.")]
    GameObject padLibre;

    [SerializeField, Tooltip("El lector de golpes -HitReadout-. Encendido en el modo libre, " +
                             "donde decir qué pieza suena es la mitad de lo que el modo ofrece, " +
                             "y apagado en el menú, donde solo diría qué botón se pulsó. " +
                             "Dentro del tutorial manda el conductor, que es el único que sabe " +
                             "en qué paso va.")]
    GameObject lector;

    [Header("La fila de pads del menú")]
    [SerializeField, Tooltip("Las cinco plazas, DE IZQUIERDA A DERECHA. Qué dice y qué pide " +
                             "cada una en cada estado lo decide OpcionesDeMenu, que se prueba " +
                             "sin escena; aquí solo se aplican. Un pad en el orden equivocado " +
                             "pone las etiquetas en los pads de al lado, que es el defecto que " +
                             "ya se reportó como «le di a salir y me salió el de tocar».")]
    PadDeMenu[] fila;

    EstadoApp.Estado estado;

    /// Si el tutorial ya se vio. Se lee UNA VEZ, en Start, porque es la marca en disco y leerla
    /// otra vez al salir de la bienvenida la daría por buena justo despues de que el tutorial la
    /// escribiera.
    bool tutorialVisto;

    /// Si la salida ya volcó. Evita el segundo archivo de traza por sesión: ver OnApplicationQuit.
    bool volcadoEnLaSalida;

    /// Lo que se lee al entrar en el modo libre.
    ///
    /// REPORTADO CON EL VISOR PUESTO: «hacer un texto emergente al momento de entrar al modo
    /// libre que dé la señalización de dónde está el pad para volver al menú, para que no se
    /// esté perdiendo al momento de buscarlo». Pasa porque ese pad está a +105°, fuera del arco
    /// de golpeo: está ahí para que no se pulse por accidente en pleno redoble, y el precio es
    /// que hay que girar la cabeza para encontrarlo.
    ///
    /// DICE DÓNDE Y NO QUÉ. «Pulsa MENÚ para salir» no ayuda a quien no sabe dónde está MENÚ.
    const string AvisoDeLaSalida = "Para volver al menú, el pad de tu derecha, pasado el tom";

    Coroutine avisoEnCurso;

    /// Qué ritmo se eligió en la primera pantalla del selector.
    ///
    /// SE GUARDA EL NOMBRE Y NO EL ÍNDICE. El índice solo significa algo junto a la lista de
    /// ritmos del momento; el nombre se explica solo en la traza, que es donde se lee cuando algo
    /// salió raro y no hay forma de preguntar.
    string ritmoElegido = "";

    /// Qué pista se eligió en el selector.
    ///
    /// SE RECUERDA PORQUE `PedirOtraVez` NO LLEVA DATO. Desde la pantalla de resultados se pide
    /// «otra vez» y nadie dice otra vez QUÉ: sin esta memoria, repetir tocaría la primera pista
    /// del catálogo y el jugador vería cambiarse la canción al pedir repetirla.
    int pistaElegida;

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
        Exigir(panelInfo, "panelInfo");

        if (fila == null || fila.Length < OpcionesDeMenu.Plazas)
            Debug.LogError($"[FlujoApp] '{name}' tiene {(fila == null ? 0 : fila.Length)} plazas " +
                           $"de menu y hacen falta {OpcionesDeMenu.Plazas}: las opciones que " +
                           "sobren no se podrian ofrecer y el menu quedaria incompleto.", this);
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
        // EL AVISO ES SOBRE LOS RITMOS, NO SOBRE LAS PISTAS. Con el selector en dos pasos, doce
        // pistas caben de sobra: lo que no cabe son mas de cuatro RITMOS en la primera pantalla,
        // ni mas de cuatro velocidades dentro de uno.
        if (catalogo != null)
        {
            var ritmos = catalogo.Ritmos();
            if (ritmos.Length > OpcionesDeMenu.OpcionesQueCaben)
                Traza.Anota($"[FlujoApp] hay {ritmos.Length} ritmos y en la pantalla caben " +
                            $"{OpcionesDeMenu.OpcionesQueCaben}: sobran los ultimos");

            foreach (var ritmo in ritmos)
            {
                int cuantas = catalogo.PistasDelRitmo(ritmo).Length;
                if (cuantas > OpcionesDeMenu.OpcionesQueCaben)
                    Traza.Anota($"[FlujoApp] el ritmo {ritmo} tiene {cuantas} velocidades y " +
                                $"caben {OpcionesDeMenu.OpcionesQueCaben}");
            }
        }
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

    void AlPedir(EstadoApp.Evento evento, int dato)
    {
        Traza.Anota($"menu pide {evento}" +
                    (evento == EstadoApp.Evento.PedirCancion ? $" ({dato})" : ""));

        // LA ELECCIÓN SE GUARDA ANTES DE CAMBIAR DE ESTADO. Al entrar en Tocando ya hace falta
        // saber qué pista es, y `PedirOtraVez` no trae dato: lo que se guarda aquí es lo que
        // repetirá la pantalla de resultados.
        if (evento == EstadoApp.Evento.PedirCancion) pistaElegida = dato;

        if (evento == EstadoApp.Evento.PedirRitmo)
        {
            var ritmos = catalogo != null ? catalogo.Ritmos() : new string[0];
            ritmoElegido = dato >= 0 && dato < ritmos.Length ? ritmos[dato] : "";
            Traza.Anota($"ritmo elegido: {ritmoElegido}");
        }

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

        bool enLibre = estado == EstadoApp.Estado.Libre;

        // EL KIT TAMBIÉN SE ENCIENDE EN EL MODO LIBRE. Es la diferencia entre el modo libre y
        // la canción: las mismas piezas, sin notas que seguir y sin nada que se mida.
        if (kit != null)   kit.SetActive(estado == EstadoApp.Estado.Tutorial ||
                                         estado == EstadoApp.Estado.Tocando ||
                                         enLibre);

        // La fila se enciende si el estado ofrece algo en ella. En el modo libre no: su salida
        // es el pad que cuelga del kit.
        if (menu != null)  menu.SetActive(OpcionesDeMenu.UsaLaFila(estado));
        if (panel != null) panel.Mostrar(false);
        if (panelInfo != null) panelInfo.Mostrar(estado == EstadoApp.Estado.Info);
        if (padLibre != null) padLibre.SetActive(enLibre);

        // EL AVISO DEL MODO LIBRE SE LIMPIA SIEMPRE Y SE PONE SOLO EN SU ESTADO. Limpiar aquí,
        // antes del switch, es lo que evita que el destello de la salida siga pulsando en la
        // canción siguiente: un pad marcado durante una pista parecería la nota que toca.
        LimpiarAvisoDeLaSalida();
        if (enLibre) AvisarDeLaSalida();
        if (marcadorVisible != null)
            marcadorVisible.SetActive(estado == EstadoApp.Estado.Tocando);

        // El lector, fuera del tutorial. Dentro, lo gobierna TutorialRunner, que lo enciende
        // solo en el paso de las intensidades y lo deja como estaba al acabar.
        if (lector != null && estado != EstadoApp.Estado.Tutorial) lector.SetActive(enLibre);

        AplicarFila(estado);

        switch (estado)
        {
            case EstadoApp.Estado.Tutorial:
                // CUATRO PIEZAS, NO LAS SIETE. Caben en una fila con cero recorrido vertical: el
                // kit entero a la vista, que es lo que se pidió tras probarlo. Ver
                // TutorialRunner.PiezasDelTutorial, que explica qué se paga.
                //
                // Y SE ARMA ANTES DE Comenzar, porque el conductor construye el paso de recorrer
                // el kit con los pads ENCENDIDOS: al revés pediría golpear pads apagados.
                if (kitPorCancion != null)
                    kitPorCancion.Aplicar(TutorialRunner.PiezasDelTutorial);
                if (tutorial != null) tutorial.Comenzar();
                break;

            case EstadoApp.Estado.Libre:
                // «La batería entera», que es lo que el modo libre ofrece.
                if (kitPorCancion != null) kitPorCancion.Completo();
                break;

            // CADA PANTALLA DEL SELECTOR SE SALTA A SÍ MISMA CUANDO NO TIENE NADA QUE
            // PREGUNTAR. Enseñar una pantalla con una sola opción es pedir un golpe para no
            // decidir nada, y con el catálogo vacío sería pedirlo para nada.
            case EstadoApp.Estado.Seleccion:
            {
                var ritmos = catalogo != null ? catalogo.Ritmos() : new string[0];

                if (ritmos.Length == 0)
                {
                    Traza.Anota("seleccion: catalogo vacio, a la pista de reserva");
                    pistaElegida = 0;
                    Disparar(EstadoApp.Evento.PedirCancion);
                }
                else if (ritmos.Length == 1)
                {
                    Traza.Anota($"seleccion: un solo ritmo ({ritmos[0]}), paso de largo");
                    ritmoElegido = ritmos[0];
                    Disparar(EstadoApp.Evento.PedirRitmo);
                }
                break;
            }

            case EstadoApp.Estado.Velocidad:
            {
                var pistas = PistasDelRitmoElegido();

                if (pistas.Length == 0)
                {
                    // No debería pasar: se llega aquí eligiendo un ritmo que existe. Si pasa, se
                    // vuelve al menú en vez de dejar una pantalla con un solo pad de salida que
                    // el jugador no entendería.
                    Traza.Anota($"velocidad: el ritmo '{ritmoElegido}' no tiene pistas; al menu");
                    Disparar(EstadoApp.Evento.PedirMenu);
                }
                else if (pistas.Length == 1)
                {
                    Traza.Anota($"velocidad: {ritmoElegido} tiene una sola, paso de largo");
                    pistaElegida = pistas[0];
                    Disparar(EstadoApp.Evento.PedirCancion);
                }
                break;
            }

            case EstadoApp.Estado.Tocando:
                if (marcador != null) marcador.Reiniciar();

                // LA PISTA SE PASA ANTES DE Comenzar. El spawner resuelve ahí el destino de cada
                // nota, así que decírselo después sería decírselo para la canción siguiente.
                if (spawner != null && catalogo != null)
                    spawner.Usar(catalogo.Pista(pistaElegida));

                // Y EL KIT SE ARMA ANTES QUE EL SPAWNER, por lo mismo: el destino de cada nota
                // es la POSICIÓN de su pad, y recolocar los pads después de resolverlos dejaría
                // las notas viajando a donde los pads estaban.
                if (kitPorCancion != null && spawner != null && spawner.Pista != null)
                    kitPorCancion.Aplicar(spawner.Pista.PiezasUsadas());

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

    /// Pone en cada plaza de la fila lo que ese estado ofrece, y apaga las que no usa.
    ///
    /// LOS MISMOS CINCO PADS SIRVEN PARA TODAS LAS PANTALLAS. Construir una fila por estado
    /// sería geometría duplicada que habría que mantener cuadrada a mano, y pads de más en el
    /// espacio donde el jugador mueve las baquetas.
    ///
    /// EL ORDEN ES: ENCENDER Y LUEGO REASIGNAR. Al revés no funciona y el compilador no lo
    /// dice: `PadDeMenu` guarda su rótulo en Awake, y un objeto apagado no ha pasado por Awake
    /// todavía, así que reasignarlo antes de encenderlo cambia la acción y NO el texto. Es
    /// exactamente la forma del defecto que ya se reportó: «le di a salir y me salió el de
    /// tocar».
    void AplicarFila(EstadoApp.Estado estado)
    {
        if (fila == null) return;

        // LAS DOS PANTALLAS DEL SELECTOR SON LAS ÚNICAS CUYA FILA DEPENDE DE DATOS y no de la
        // tabla: las etiquetas salen del catálogo.
        var opciones = OpcionesDeMenu.De(estado);

        if (catalogo != null)
        {
            if (estado == EstadoApp.Estado.Seleccion && catalogo.Ritmos().Length > 1)
                opciones = OpcionesDeMenu.DeSeleccion(catalogo.Ritmos());

            else if (estado == EstadoApp.Estado.Velocidad)
            {
                var pistas = PistasDelRitmoElegido();
                if (pistas.Length > 1)
                    opciones = OpcionesDeMenu.DeVelocidad(EtiquetasDeVelocidad(pistas), pistas);
            }
        }
        for (int i = 0; i < fila.Length; i++)
        {
            if (fila[i] == null) continue;

            // Una plaza que la tabla no cubre se apaga. Pasa si alguien añade un pad a la fila
            // y no toca la tabla: apagado se ve, y un pad mudo que responde no.
            var opcion = i < opciones.Length ? opciones[i] : new OpcionesDeMenu.Opcion();

            fila[i].gameObject.SetActive(opcion.Hay);
            if (opcion.Hay) fila[i].Reasignar(opcion.Evento, opcion.Etiqueta, opcion.Dato);
        }
    }

    /// Marca la salida del modo libre y dice dónde está.
    ///
    /// EL DESTELLO SE QUEDA TODO EL MODO LIBRE Y EL TEXTO NO. El texto se lee una vez y después
    /// estorba, pero quien quiere salir puede querer salir diez minutos más tarde, cuando ya no
    /// recuerda el aviso: un pad que sigue pulsando se encuentra girando la cabeza. En el modo
    /// libre no hay nada que medir ni notas que mirar, así que ese pulso no compite con nada.
    void AvisarDeLaSalida()
    {
        var pad = padLibre != null ? padLibre.GetComponent<DrumPad>() : null;
        if (destello != null && pad != null) destello.Marcar(pad, true);

        if (rotulo == null) return;
        rotulo.Mostrar(Renglones.Partir(AvisoDeLaSalida));
        avisoEnCurso = StartCoroutine(QuitarElAviso(Lectura.Segundos(AvisoDeLaSalida)));
    }

    IEnumerator QuitarElAviso(float segundos)
    {
        yield return new WaitForSeconds(segundos);
        if (rotulo != null) rotulo.Mostrar(null);
        avisoEnCurso = null;
    }

    void LimpiarAvisoDeLaSalida()
    {
        if (avisoEnCurso != null) { StopCoroutine(avisoEnCurso); avisoEnCurso = null; }

        // EL RÓTULO SOLO SE BORRA SI ERA NUESTRO. Borrarlo siempre pisaría el del tutorial: el
        // flujo entra en Tutorial, limpia, y el conductor escribe su primera frase después. El
        // orden lo salva hoy, pero no hace falta depender de él.
        if (estado != EstadoApp.Estado.Tutorial && rotulo != null) rotulo.Mostrar(null);
        if (destello != null) destello.DesmarcarTodos();
    }

    /// Las pistas del ritmo que se eligió, de más lenta a más rápida.
    int[] PistasDelRitmoElegido()
        => catalogo != null && !string.IsNullOrEmpty(ritmoElegido)
            ? catalogo.PistasDelRitmo(ritmoElegido)
            : new int[0];

    /// Los rótulos de la segunda pantalla: LENTO, MEDIO, RÁPIDO.
    string[] EtiquetasDeVelocidad(int[] pistas)
    {
        var etiquetas = new string[pistas.Length];
        for (int i = 0; i < pistas.Length; i++)
        {
            var pista = catalogo.Pista(pistas[i]);
            etiquetas[i] = Catalogo.EtiquetaDeVelocidad(pistas.Length, i,
                                                        pista != null ? pista.bpm : 0.0);
        }
        return etiquetas;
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
