using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Conduce el tutorial dentro de la escena.
///
/// Es un DrumHitSink: se enchufa al flujo de golpes que ya existe en vez de duplicarlo.
/// Mientras está activo recibe los golpes del jugador; al terminar se aparta.
///
/// Traduce DrumHit a GolpeTutorial. Es el único sitio donde hay escena, y por eso el único que
/// necesita saber de pads.
public sealed class TutorialRunner : DrumHitSink
{
    [SerializeField] Demostrador demostrador;
    [SerializeField] DrumPad[] pads;

    [SerializeField, Tooltip("El juego, que arranca cuando el tutorial termina. Si se deja " +
                             "vacío, el juego tiene que arrancar por su cuenta.")]
    ArranqueDePrueba juego;

    [SerializeField, Tooltip("Marca el pad que se espera, con un pulso que no se apaga.")]
    DestelloPad destello;

    [SerializeField, Tooltip("La baqueta que baja y golpea. Enseña la acción, no el objetivo.")]
    BaquetaFantasma fantasma;

    [SerializeField, Tooltip("El rótulo de cada paso, sobre el kit.")]
    RotuloTutorial rotulo;

    [SerializeField, Tooltip("Pad sobre el que se enseña el pulso y la intensidad. El bombo " +
                             "es el más grande y el más fácil de acertar sin práctica.")]
    DrumPad padDeEnsayo;

    [SerializeField, Tooltip("El lector de golpes -HitReadout-, que dice qué pieza se registró " +
                             "y con qué potencia. Se enciende SOLO en el paso de las " +
                             "intensidades: ahí es la prueba de que el sistema distingue los " +
                             "tres niveles, y en los otros pasos es texto que compite con la " +
                             "consigna. Al acabar el tutorial se deja como estaba.")]
    GameObject lector;

    [SerializeField, Tooltip("Ventanas de juicio para el paso del pulso, en milisegundos. " +
                             "Son las mismas que usa el juego: si el tutorial aprobara con " +
                             "una ventana más ancha, alguien pasaría aquí y fallaría allí.")]
    double ventanaPerfectMs = 25.0;

    [SerializeField] double ventanaGoodMs = 60.0;

    [SerializeField, Tooltip("Segundos que dura un intento, contados desde que acaba la " +
                             "demostración. NO se reinicia al golpear: si lo hiciera, quien " +
                             "machaca pads equivocados no agotaría nunca los tres intentos.")]
    float plazoDeIntento = 8f;

    [SerializeField, Tooltip("Separación entre golpes al demostrar el kit, en segundos.")]
    float separacionDemo = 0.6f;

    GuionTutorial guion;
    GuionTutorial guionAnterior;
    PlazoDeIntento plazoActual;
    EcoRitmico eco;
    readonly List<float> segundosPorPaso = new List<float>();

    /// Los golpes crudos. Acotados: el tutorial son cuatro pasos cortos, pero un pad que se
    /// disparase en bucle no debe poder llenar la memoria del visor.
    const int MaximoGolpesRegistrados = 500;
    readonly List<RegistroTutorial.GolpeVolcado> golpesCrudos =
        new List<RegistroTutorial.GolpeVolcado>(MaximoGolpesRegistrados);

    /// El tiempo hasta el primer golpe de cada paso. Ver PrimerGolpe: llevaba tres defectos
    /// cuando eran una lista y una bandera aqui dentro.
    readonly PrimerGolpe primerGolpe = new PrimerGolpe();

    /// Cuándo terminó de sonar la demostración del paso en curso. Es el origen contra el que
    /// se mide si el usuario entendió: lo que tardó desde que dejó de ver la demostración.
    float finDeLaDemostracion = -1f;
    float inicioDelPaso;
    PasoTutorial pasoCronometrandose;
    int pasosCronometrados;

    /// Como estaba el lector antes del tutorial. SE RESTAURA Y NO SE APAGA: el lector es de la
    /// escena, no del tutorial, y dejarlo apagado le quitaria al juego un indicador que la
    /// demostracion del 21-sep usa para ensenar que el sistema identifica la pieza.
    bool lectorEstabaEncendido;
    Coroutine enCurso;

    /// Las piezas con las que se ensena, de izquierda a derecha.
    ///
    /// CUATRO Y NO SIETE, Y NO ES UN RECORTE: con cuatro caben en una sola fila, a un radio y una
    /// altura, con CERO recorrido vertical, o sea el kit entero dentro del campo de vision.
    /// Reportado con el visor puesto: con las siete hay que girar la cabeza buscando pads, y el
    /// paso de recorrer el kit fue el mas largo de la corrida medida -21.1 s.
    ///
    /// LO QUE EL TUTORIAL ENSENA ES LA INTERACCION, NO EL INVENTARIO. Los pasos 1, 3 y 4 usan
    /// solo el pad de ensayo; el unico que toca las demas es el paso 2, y ahi pasa de buscar a
    /// barrer de izquierda a derecha. Las siete viven en el modo libre, que es «la bateria
    /// entera» y ya senala su salida.
    ///
    /// EL BOMBO ESTA EN LA LISTA A PROPOSITO: es el pad de ensayo de los pasos del pulso y de las
    /// intensidades. Sin el, esos dos pasos se demostrarian sobre una pieza apagada.
    ///
    /// LO QUE SE PAGA, dicho claro: el acta mide RANGO DE ALCANCE y el kit extendido es lo que lo
    /// ejercita. Con esto, el primer contacto con el alcance largo pasa a ser el modo libre o la
    /// cancion, no el tutorial.
    public static readonly string[] PiezasDelTutorial =
        { "HiHat", "Tarola", "Bombo", "Platillo" };

    public bool Activo => guion != null && !guion.Terminado;
    public event System.Action Terminado;

    void Awake()
    {
        CompactarPads();

        if (demostrador == null)
            Debug.LogError($"[TutorialRunner] '{name}' no tiene demostrador: el tutorial " +
                           "arrancaria sin mostrar nada y el usuario veria una espera en " +
                           "silencio.", this);
        if (pads == null || pads.Length == 0)
            Debug.LogError($"[TutorialRunner] '{name}' no tiene pads: el paso de recorrer el " +
                           "kit no podria completarse nunca.", this);
        if (padDeEnsayo == null)
            Debug.LogError($"[TutorialRunner] '{name}' no tiene pad de ensayo: los pasos del " +
                           "pulso y la intensidad no tendrian donde demostrarse.", this);
    }

    /// Quita los huecos del array de pads.
    ///
    /// EL GUARDIAN MEDIA EL CONTINENTE Y NO EL CONTENIDO. Comprobaba `pads.Length == 0`, que
    /// con diez ranuras y tres vacias daba por bueno un array roto: la octava lectura lanzaba
    /// NullReferenceException y el tutorial moria sin rastro. La traza decia «pads=10», que
    /// era la longitud, y la longitud estaba bien.
    ///
    /// Los huecos salen de reconstruir el menu: el cableador recogia TODOS los DrumPad de la
    /// escena, incluidos los tres del menu, y al destruirse esos para rehacerlos Unity deja la
    /// referencia en cero CONSERVANDO el tamano del array.
    void CompactarPads()
    {
        if (pads == null) return;

        int vivos = 0;
        for (int i = 0; i < pads.Length; i++)
            if (pads[i] != null) pads[vivos++] = pads[i];

        if (vivos == pads.Length) return;

        Traza.Anota($"pads tenia {pads.Length - vivos} huecos vacios; compactado a {vivos}");
        System.Array.Resize(ref pads, vivos);
    }

    /// Arranca el tutorial. Lo llama quien decide que toca verlo.
    ///
    /// TODO EL CUERPO VA EN UN try. Una excepcion aqui sube hasta el limite del mensaje de
    /// Unity, que la reporta por Debug.LogException: el unico canal que en este visor no llega
    /// a ninguna parte. El try de AlCambiarDePaso estaba un nivel demasiado adentro y no la
    /// veia, asi que el tutorial moria en silencio y el flujo se quedaba en Tutorial para
    /// siempre, con el menu ya apagado y sin ninguna salida.
    public void Comenzar()
    {
        try
        {
            Arrancar();
        }
        catch (System.Exception e)
        {
            Traza.Anota($"EXCEPCION en Comenzar: {e.GetType().Name}: {e.Message}");
            // Y HAY QUE BORRAR EL ROTULO. Desde que comparte sitio con el marcador, dejarlo
            // puesto significa que el texto muerto del tutorial queda solapado sobre la
            // puntuacion de la partida siguiente. Cuando el rotulo vivia sobre el bombo, a 56
            // cm de distancia, el solape no se veia y el descuido no costaba nada.
            if (rotulo != null) rotulo.Mostrar(null);
            RestaurarLector();
            // Soltar el juego es imprescindible: si el tutorial muere y nadie avisa, el flujo
            // se queda esperando un evento que ya no va a llegar.
            SoltarElJuego();
            Terminado?.Invoke();
        }
    }

    void Arrancar()
    {
        Traza.Anota($"tutorial Comenzar: pads={(pads == null ? 0 : pads.Length)} " +
                    $"demostrador={(demostrador != null)} ensayo={(padDeEnsayo != null)} " +
                    $"rotulo={(rotulo != null)} fantasma={(fantasma != null)}");

        if (pads == null || pads.Length == 0 || demostrador == null || padDeEnsayo == null)
        {
            Traza.Anota("tutorial ABORTA: le falta algo");
            if (rotulo != null) rotulo.Mostrar(null);   // ver el aborto por excepción
            RestaurarLector();
            // Ya se avisó en Awake. Arrancar a medias dejaría al usuario esperando ante una
            // escena que no va a hacer nada; y si el juego quedó esperando señal, hay que
            // soltarlo o nadie lo arranca nunca.
            SoltarElJuego();
            Terminado?.Invoke();
            return;
        }

        // SOLO LAS PIEZAS ENCENDIDAS. El paso de recorrer el kit se construye con lo que hay en
        // escena, no con el array entero: quien decide cuantas piezas tiene el tutorial es
        // FlujoApp, que las arma con KitPorCancion antes de llamar aqui. Con los nombres de los
        // siete, el paso pediria golpear pads apagados y no se completaria nunca.
        var vivos = new List<string>(pads.Length);
        foreach (var p in pads)
            if (p != null && p.gameObject.activeInHierarchy) vivos.Add(p.NombrePieza);

        if (vivos.Count == 0)
        {
            // Ningun pad encendido es un cableado roto, no un tutorial de cero piezas.
            Traza.Anota("tutorial ABORTA: ningun pad encendido");
            if (rotulo != null) rotulo.Mostrar(null);
            RestaurarLector();
            SoltarElJuego();
            Terminado?.Invoke();
            return;
        }

        var nombres = vivos.ToArray();

        guion = new GuionTutorial(new PasoTutorial[]
        {
            new PasoPrimerGolpe(),
            new PasoRecorrerKit(nombres),
            new PasoSeguirPulso(notas: 8, aciertosNecesarios: 3,
                                pieza: padDeEnsayo != null ? padDeEnsayo.NombrePieza : null),
            new PasoIntensidades(),
        });

        // Se recuerda ANTES de tocarlo, y se apaga: los tres primeros pasos no lo quieren.
        if (lector != null)
        {
            lectorEstabaEncendido = lector.activeSelf;
            lector.SetActive(false);
        }

        segundosPorPaso.Clear();
        golpesCrudos.Clear();
        primerGolpe.Reiniciar();
        finDeLaDemostracion = -1f;
        pasosCronometrados = 0;
        pasoCronometrandose = null;
        felicitacion = 0;

        // volcado SE REINICIA. Es el guardián que impide escribir dos veces el mismo registro;
        // dejarlo puesto hacía que una segunda vuelta al tutorial —la que se pide desde el pad
        // TUTORIAL del menú— no volcara nada, y sin registro no hay evidencia de la medida 6
        // para ese participante.
        volcado = false;

        // Y se suelta la suscripción del guion anterior. El viejo ya no dispara nada porque se
        // descarta, pero dejar la referencia es cómo se acumulan oyentes que nadie quita.
        if (guionAnterior != null) guionAnterior.PasoCambiado -= AlCambiarDePaso;
        guionAnterior = guion;
        guion.PasoCambiado += AlCambiarDePaso;
        AlCambiarDePaso(guion.PasoActual);
    }

    public override void Handle(in DrumHit hit)
    {
        if (!Activo || hit.Pad == null) return;

        // EL CONDUCTOR NO PUEDE CONTAR SUS PROPIAS DEMOSTRACIONES.
        //
        // El fanout reparte cada golpe a todos sus destinos, y este conductor es uno de
        // ellos: sin este filtro, los golpes sinteticos del Demostrador vuelven aqui y
        // completan los pasos antes de que al usuario le de tiempo a nada. La primera prueba
        // en el visor recorrio los cuatro pasos en 1.01 segundos y el usuario no vio nada.
        //
        // Es el mismo filtro que ya lleva HapticSink, por la misma razon y con el mismo
        // predicado. Haberlo puesto alli y no aqui fue el defecto.
        if (!HapticSink.VieneDeUnaMano(hit.Hand)) return;

        // El veredicto solo lo mira el paso del pulso, y ahí tiene que ser REAL: si siempre se
        // pasara Perfect, PasoSeguirPulso —que cuenta como acierto todo lo que no sea Miss—
        // aprobaría con tres golpes cualesquiera y dejaría de medir ritmo.
        double desfaseMs = 0.0;
        var veredicto = eco != null
            ? eco.Juzgar(hit.ImpactDsp, out desfaseMs)
            : HitJudge.Veredicto.Perfect;

        var paso = guion.PasoActual;
        int antes = paso != null ? paso.Progreso : 0;

        AnotarGolpe(paso, hit, veredicto, desfaseMs);

        guion.Registrar(new GolpeTutorial(hit.Pad.NombrePieza, hit.Intensidad, veredicto));

        // EL PLAZO SE REINICIA AL AVANZAR, no al golpear. Quien va lento pero acertando no
        // debe perder el intento a mitad: tocar siete piezas con calma pasa de ocho segundos
        // con facilidad. Y quien machaca el mismo pad sin entender no avanza, asi que el
        // plazo le sigue corriendo y agota los tres intentos como debe.
        if (plazoActual != null && paso != null && paso.Progreso > antes)
            plazoActual.Avance();

        // EL MARCADOR DE NIVELES SE REPINTA AL CONSEGUIR UNO, y solo entonces: son tres veces
        // por paso como maximo, no una por golpe. Repintarlo en cada golpe compondria una cadena
        // en el camino del golpe para decir lo mismo que ya decia.
        if (rotulo != null && paso is PasoIntensidades && paso.Progreso > antes)
            rotulo.Mostrar(ConsignaDe(paso));
    }

    /// LA CONSIGNA. Lo que se queda en pantalla MIENTRAS el usuario intenta.
    ///
    /// Tres o cuatro palabras, y es a propósito: el plazo del intento son 8 s contados desde que
    /// acaba la demostración, así que una frase larga aquí se come el plazo leyendo. Lo que
    /// explica el paso es la presentación, y esa va en la pausa, cuando el reloj no corre.
    ///
    /// LA PALABRA «PULSO» NO APARECE. Se queda en PasoSeguirPulso, en IT.2 y en los documentos,
    /// que es donde es término técnico; a alguien que acaba de ponerse un visor «sigue el pulso»
    /// le dice menos que «sigue el ritmo».
    public static string FraseDe(PasoTutorial paso)
    {
        switch (paso)
        {
            case PasoPrimerGolpe _:  return "Toca la pieza";
            case PasoRecorrerKit _:  return "Toca todas las piezas";
            case PasoSeguirPulso _:  return "Sigue el ritmo";
            case PasoIntensidades _: return "Suave, medio y fuerte";
            default:                 return null;
        }
    }

    /// LA PRESENTACIÓN. La frase que explica el paso ANTES de demostrarlo.
    ///
    /// Se muestra en la pausa que ya existía entre pasos, cuando el reloj del intento todavía no
    /// corre. Es la mitad nueva de la copia: antes el rótulo tenía un solo nivel y tenía que
    /// servir para explicar y para recordar, y como el plazo lo obligaba a ser corto, explicaba
    /// poco. Separarlo en dos deja cada frase hacer una cosa.
    public static string PresentacionDe(PasoTutorial paso)
    {
        switch (paso)
        {
            case PasoPrimerGolpe _:
                return "La punta de la baqueta es lo que cuenta. Mira y repite.";
            case PasoRecorrerKit _:
                return "Ahora conoce el kit: toca todas las piezas, en el orden que quieras.";
            case PasoSeguirPulso _:
                return "Suena un ritmo constante. Intenta seguirlo con la baqueta.";
            case PasoIntensidades _:
                return "Puedes golpear con tres fuerzas distintas: suave, medio y fuerte. "
                     + "Prueba cada una.";
            default:
                return null;
        }
    }

    /// Lo primero que se lee en toda la aplicación después de la bienvenida.
    ///
    /// AQUÍ SÍ DICE «BIENVENIDO», y la cortinilla no: si lo dijeran las dos, la primera
    /// impresión sería que la aplicación se repite. La cortinilla dice el nombre; esto saluda.
    public const string Apertura =
        "Bienvenido a nuestra batería virtual. Vamos con los primeros pasos.";

    /// El cierre. Es donde se acaba el tutorial y empieza lo demás.
    public const string Cierre = "¡Bien hecho! Bueno, comencemos.";

    /// La consigna del paso, con el marcador de niveles si el paso lo tiene.
    ///
    /// El marcador es lo que convierte «puedes golpear con tres fuerzas» en algo observable:
    /// sin él, quien golpea tres veces fuerte no tiene forma de saber por qué no avanza.
    public static string ConsignaDe(PasoTutorial paso)
    {
        string frase = FraseDe(paso);
        if (frase != null && paso is PasoIntensidades niveles)
            return $"{frase}\n{niveles.Marcador()}";
        return frase;
    }

    /// El número del paso, para que el rótulo diga por dónde va.
    ///
    /// Sin esto el tutorial no tiene forma: cada paso parece el mismo y no hay manera de saber
    /// si queda mucho. Un «2 de 4» convierte una secuencia indistinta en un recorrido.
    static int NumeroDe(PasoTutorial paso)
    {
        switch (paso)
        {
            case PasoPrimerGolpe _:  return 1;
            case PasoRecorrerKit _:  return 2;
            case PasoSeguirPulso _:  return 3;
            case PasoIntensidades _: return 4;
            default:                 return 0;
        }
    }

    /// Lo que se dice al cerrar un paso. Alterna para que no suene a máquina.
    static readonly string[] Felicitaciones =
        { "¡Bien hecho!", "¡Eso es!", "¡Muy bien!", "¡Perfecto!" };

    /// Lo que se dice cuando un paso se agota sin lograrse.
    ///
    /// NO dice que se falló. El tutorial enseña, no evalúa, y alguien que acaba de empezar no
    /// necesita que le confirmen que no le salió: ya lo sabe.
    const string Seguimos = "Seguimos";

    void AlCambiarDePaso(PasoTutorial paso)
    {
        // TODO EL CUERPO VA EN UN try. Una excepcion aqui deja el tutorial muerto sin rastro:
        // Debug.Log no llega a logcat ni en una build de diagnostico —comprobado sobre el log
        // crudo del visor, donde no aparece ni una linea de Unity— asi que una excepcion y sus
        // trazas son igual de invisibles. La traza en archivo es el unico canal que funciona,
        // y por eso el error se escribe ahi.
        try
        {
            // Cada paso vuelve a medir desde cero cuánto tarda el usuario en hacer algo. Y la
            // demostración del paso nuevo todavía no ha terminado, así que no hay origen válido
            // hasta que termine: dejarlo con el del paso anterior daría tiempos negativos o
            // absurdamente largos.
            finDeLaDemostracion = -1f;

            Conducir(paso);
        }
        catch (System.Exception e)
        {
            Traza.Anota($"EXCEPCION en AlCambiarDePaso: {e.GetType().Name}: {e.Message}");
            Traza.Anota($"   en {e.StackTrace?.Split('\n')[0]?.Trim()}");
        }
    }

    void Conducir(PasoTutorial paso)
    {
        if (enCurso != null) StopCoroutine(enCurso);

        // El tiempo se cierra AQUI, al cambiar de paso, y no solo al vencer el plazo. Antes
        // un paso completado golpeando no anotaba nada, asi que la lista de tiempos quedaba
        // mas corta que la de resultados y los dos se desalineaban: el tiempo del primer paso
        // acababa atribuido al segundo.
        CerrarTiempoDelPaso();

        if (destello != null) destello.DesmarcarTodos();

        if (paso == null)
        {
            enCurso = StartCoroutine(Despedir());
            return;
        }

        // El reloj arranca al ENTRAR en el paso, no en cada intento. Antes se reiniciaba en
        // los reintentos y el registro guardaba solo lo que duro el ultimo: la primera prueba
        // real anoto 9 s en un paso que costo tres intentos y casi treinta segundos. El tiempo
        // por paso es evidencia de la medida 6, y medir un tercio de el no sirve de nada.
        bool esPasoNuevo = !ReferenceEquals(paso, pasoCronometrandose);
        if (esPasoNuevo)
        {
            pasoCronometrandose = paso;
            inicioDelPaso = Time.unscaledTime;
        }

        Traza.Anota($"paso {NumeroDe(paso)} ({paso.Id}) " +
                    (esPasoNuevo ? "entra" : "reintento"));
        enCurso = StartCoroutine(PresentarYDemostrar(paso, esPasoNuevo));
    }


    double ultimoDsp;

    /// Una demostración: la baqueta baja y el sonido cae cuando toca el pad.
    ///
    /// EL SONIDO SE AGENDA PARA EL INSTANTE DEL CONTACTO, no para ahora. Si sonara al empezar
    /// la bajada, el usuario vería la baqueta en el aire y oiría el golpe: dos cosas que no
    /// casan, y la demostración dejaría de parecer un golpe.
    IEnumerator Demostrar1(DrumPad pad, int intensidad)
    {
        if (fantasma == null)
        {
            ultimoDsp = demostrador.Golpear(pad, intensidad);
            yield return new WaitForSeconds(0.9f);
            yield break;
        }

        var animacion = StartCoroutine(fantasma.Golpear(pad));

        // EL MARGEN DE AGENDA SE DESCUENTA DE LA ESPERA.
        //
        // Golpear agenda el sonido en dspTime mas su margen, asi que esperar hasta el contacto
        // y agendar entonces ponia el sonido 50 ms DESPUES de ver la baqueta tocar el pad. Y la
        // rejilla del paso del pulso se ancla al sonido: quien se sincroniza con lo que ve -y
        // en realidad virtual el canal visual manda- llegaba 50 ms adelantado sin cometer un
        // solo error propio. Son 50 ms sobre una ventana de 60, en un proyecto cuyo hito
        // Go/No-Go presupuesta 30 ms para el sistema entero.
        float hastaElContacto = fantasma.Duracion - 0.12f - (float)demostrador.Margen;
        if (hastaElContacto > 0f) yield return new WaitForSeconds(hastaElContacto);

        ultimoDsp = demostrador.Golpear(pad, intensidad);
        yield return animacion;
    }

    /// Espera hasta un instante del reloj de audio.
    ///
    /// Encadenar WaitForSeconds acumula el error de cuantizacion de cada fotograma. Esperar
    /// contra dspTime deja ese error en uno solo y no creciente, que es la misma razon por la
    /// que el metronomo de pruebas coloca cada pulso desde su numero de beat en vez de sumar
    /// intervalos.
    IEnumerator EsperarHasta(double dsp)
    {
        while (AudioSettings.dspTime < dsp) yield return null;
    }

    void Marcar(DrumPad pad)
    {
        if (destello != null) destello.Marcar(pad, true);
    }

    /// Guarda el golpe crudo y, si es el primero del paso, lo que tardó en llegar.
    void AnotarGolpe(PasoTutorial paso, in DrumHit hit, HitJudge.Veredicto veredicto,
                     double desfaseMs)
    {
        // El origen es el fin de la demostración, no el arranque del paso: el rótulo y la
        // demostración son tiempo que gobierna el sistema, y sumarlo haría que los tiempos de
        // dos pasos distintos no se pudieran comparar.
        float desdeLaDemostracion = finDeLaDemostracion >= 0f
            ? Time.unscaledTime - finDeLaDemostracion
            : -1f;

        // POR INDICE DE PASO, no anadiendo al final. `pasosCronometrados` es el paso que se
        // esta jugando: los cerrados ya se contaron. Anadiendo, un paso con tres intentos dejaba
        // tres entradas donde habia un paso y el tiempo de uno acababa atribuido al siguiente.
        primerGolpe.Anotar(pasosCronometrados, desdeLaDemostracion);

        if (golpesCrudos.Count >= MaximoGolpesRegistrados) return;

        golpesCrudos.Add(new RegistroTutorial.GolpeVolcado
        {
            paso = paso != null ? paso.Id : null,
            intento = guion.IntentoActual,
            pieza = hit.Pad != null ? hit.Pad.NombrePieza : null,
            intensidad = hit.Intensidad,
            veredicto = veredicto.ToString(),
            desfaseMs = (float)desfaseMs,
            segundoDelPaso = desdeLaDemostracion,
        });
    }

    /// Anota el tiempo del paso que acaba de terminar, si quedaba alguno por anotar.
    void CerrarTiempoDelPaso()
    {
        if (guion == null) return;
        int cerrados = guion.Resultados.Length;
        while (pasosCronometrados < cerrados)
        {
            segundosPorPaso.Add(Time.unscaledTime - inicioDelPaso);
            // Un paso sin un solo golpe valido deja -1: no es cero, es que no hubo golpe.
            primerGolpe.CerrarHasta(segundosPorPaso.Count);
            pasosCronometrados++;
        }
    }

    int felicitacion;

    /// Presenta el paso y luego lo demuestra.
    ///
    /// LA PAUSA ENTRE PASOS NO ES ADORNO. Sin ella el tutorial «simplemente inicia»: una
    /// demostración empieza encima de la anterior y no hay momento para registrar que se pasó
    /// de una cosa a otra. Un segundo y medio de rótulo a solas es lo que convierte cuatro
    /// ejercicios seguidos en un recorrido con pasos.
    IEnumerator PresentarYDemostrar(PasoTutorial paso, bool esPasoNuevo)
    {
        Traza.Anota($"presentando {paso.Id}");

        // EL LECTOR, SOLO EN ESTE PASO. Se enciende antes de la demostración para que el usuario
        // lo vea reaccionar a los golpes del fantasma: así, cuando llegue su turno, ya sabe qué
        // es ese texto y no tiene que aprender dos cosas a la vez.
        //
        // FUERA DEL `if (rotulo != null)`: el lector no depende del rótulo, y meterlo dentro
        // habría dejado el paso 4 sin su prueba justo en el caso en que el rótulo falta, que es
        // cuando más falta hace algo que se vea.
        MostrarLector(paso is PasoIntensidades);

        if (rotulo != null)
        {
            int n = NumeroDe(paso);
            string frase = ConsignaDe(paso);

            if (esPasoNuevo && n > 0)
            {
                if (n == 1)
                {
                    rotulo.Mostrar(Renglones.Partir(Apertura));
                    yield return new WaitForSeconds(Lectura.Segundos(Apertura));
                }
                else
                {
                    // El cierre del paso ANTERIOR. Se dice aquí y no al cerrarlo porque aquí es
                    // donde hay una pausa en la que cabe.
                    rotulo.Mostrar(Felicitaciones[felicitacion++ % Felicitaciones.Length]);
                    yield return new WaitForSeconds(1.2f);
                }

                // LA PAUSA SE CALCULA CON LA FRASE. Estaba fija en 1.5 s, que es lo que tarda en
                // leerse la consigna de tres palabras y no lo que tarda la presentación: la del
                // paso 4 son trece palabras y en 1.5 s no se lee.
                //
                // Se cuenta la presentación y no el «4 de 4» de arriba: el número se mira de un
                // golpe, no se lee, y cobrarle un segundo de lectura alargaría los cuatro pasos
                // por tres palabras que nadie deletrea.
                // EN VARIOS RENGLONES, NO EN UNA LINEA. Reportado con el visor puesto: una
                // frase de trece palabras en una sola linea obliga a barrer la cabeza de lado a
                // lado, y el rotulo mira a la camara, asi que el texto se mueve con ella. Los
                // segundos se siguen contando sobre la frase y no sobre el reparto: las palabras
                // son las mismas.
                string presentacion = PresentacionDe(paso);
                rotulo.Mostrar($"{n} de 4\n{Renglones.Partir(presentacion)}");
                yield return new WaitForSeconds(Lectura.Segundos(presentacion));
            }
            else if (!esPasoNuevo)
            {
                // Es un reintento. Ni felicitación ni número: solo se repite la consigna.
                rotulo.Mostrar($"{Seguimos}\n{frase}");
                yield return new WaitForSeconds(1.0f);
            }

            rotulo.Mostrar(ConsignaDe(paso));
        }

        Traza.Anota($"demostrando {paso.Id}");
        yield return DemostrarYEsperar(paso);
    }

    /// El cierre del tutorial.
    IEnumerator Despedir()
    {
        RestaurarLector();

        if (rotulo != null)
        {
            rotulo.Mostrar(Renglones.Partir(Cierre));
            yield return new WaitForSeconds(Lectura.Segundos(Cierre));
            rotulo.Mostrar(null);
        }
        Cerrar();
    }

    void MostrarLector(bool encendido)
    {
        if (lector != null) lector.SetActive(encendido);
    }

    /// Lo deja como estaba antes del tutorial. Ver `lectorEstabaEncendido`.
    void RestaurarLector()
    {
        if (lector != null) lector.SetActive(lectorEstabaEncendido);
    }

    IEnumerator DemostrarYEsperar(PasoTutorial paso)
    {
        yield return Demostrar(paso);

        // SOLO SI EL PASO NO LO FIJO YA. El paso del pulso lo fija cuando empieza el turno del
        // usuario, que es a mitad de su corrutina: ahi el metronomo sigue sonando y la corrutina
        // no vuelve hasta que el turno ha acabado. Sobreescribirlo aqui ponia el origen DESPUES
        // de los golpes que pretendia medir, y por eso ese paso daba -1 en las seis corridas.
        if (finDeLaDemostracion < 0f) finDeLaDemostracion = Time.unscaledTime;

        // El plazo corre pase lo que pase. Que no se reinicie al golpear es deliberado: si se
        // reiniciara, alguien que no ha entendido y va machacando pads equivocados no agotaría
        // nunca los tres intentos y se quedaría atrapado.
        var plazo = new PlazoDeIntento(plazoDeIntento);
        plazoActual = plazo;
        while (!plazo.Vencido)
        {
            if (!Activo || guion.PasoActual != paso) yield break;   // lo completó
            if (paso is PasoSeguirPulso pulso && pulso.NotasAgotadas) break;
            plazo.Avanzar(Time.unscaledDeltaTime);
            yield return null;
        }

        plazoActual = null;

        if (Activo && guion.PasoActual == paso)
            guion.VencioElPlazo();
    }

    IEnumerator Demostrar(PasoTutorial paso)
    {
        switch (paso)
        {
            case PasoPrimerGolpe _:
                eco = null;      // fuera del paso del pulso no se juzga el tiempo
                yield return Demostrar1(padDeEnsayo, HitIntensity.Medio);
                Marcar(padDeEnsayo);
                break;

            case PasoRecorrerKit kit:
            {
                eco = null;
                // Insiste solo en las piezas que faltan: repetir las ya tocadas alarga la
                // demostración sin enseñar nada nuevo.
                var faltan = kit.Pendientes;
                foreach (var p in pads)
                {
                    if (System.Array.IndexOf(faltan, p.NombrePieza) < 0) continue;
                    yield return Demostrar1(p, HitIntensity.Medio);
                    yield return new WaitForSeconds(separacionDemo);
                }
                // Se marcan TODAS las que faltan: el paso pide recorrer el kit, y marcar solo
                // una sugeriría un orden que el paso no impone.
                foreach (var p in pads)
                    if (System.Array.IndexOf(faltan, p.NombrePieza) >= 0) Marcar(p);
                break;
            }

            case PasoSeguirPulso _:
            {
                // EL PULSO NO SE CALLA. Es el cambio que hace que este paso funcione.
                //
                // La version anterior demostraba cuatro golpes y despues se callaba, esperando
                // al usuario un compas mas tarde. Eso pedia REPRODUCIR DE MEMORIA un pulso que
                // ya no sonaba -una tarea de memoria, no de sincronizacion- y fallo en las
                // nueve corridas medidas sin una sola excepcion. Ahora el metronomo sigue
                // sonando durante el turno del usuario: el paso pide lo que dice ensenar.
                //
                // Era ademas el unico paso con senal de DONDE -el pad pulsando- y ninguna de
                // CUANDO. Nunca recibio la intervencion que arreglo los otros tres.
                const double Segundo = 1.0;      // 60 BPM, el tempo al que desciende el acta
                const int Demostrados = 4;
                const int DelUsuario = 8;

                // ECO LIMPIO ANTES DE EMPEZAR. Las otras tres ramas lo anulan y esta no lo
                // hacia: en el primer intento quedaba null y Handle daba Perfect a todo, asi
                // que tres golpes durante la demostracion aprobaban el paso sin medir ritmo;
                // en los reintentos quedaba el rancio del intento anterior, con instantes ya
                // caducados. Ninguno de los dos comportamientos era el pretendido.
                eco = null;

                // UNA SOLA ANCLA. Medir los cuatro instantes uno a uno metia el jitter de
                // WaitForSeconds -hasta 28 ms por intervalo a 72 Hz, casi la mitad del
                // presupuesto- dentro del modelo que luego se le exige reproducir al usuario.
                double dsp0 = demostrador.Golpear(padDeEnsayo, HitIntensity.Medio);
                ultimoDsp = dsp0;

                var esperados = new double[DelUsuario];
                for (int i = 0; i < DelUsuario; i++)
                    esperados[i] = dsp0 + (Demostrados + i) * Segundo;

                // La rejilla existe ANTES del primer beat del usuario, no al terminar la
                // demostracion.
                eco = new EcoRitmico(esperados, ventanaPerfectMs, ventanaGoodMs);
                Marcar(padDeEnsayo);

                // Los tres golpes que faltan de la demostracion, y despues el acompanamiento
                // durante el turno. La baqueta fantasma solo baja mientras demuestra: cuando le
                // toca al usuario queda el clic, para que vea su propia mano y no una ajena.
                var pulso = (PasoSeguirPulso)paso;
                for (int i = 1; i < Demostrados + DelUsuario; i++)
                {
                    yield return EsperarHasta(dsp0 + i * Segundo);

                    // AQUI ACABA LA DEMOSTRACION DE ESTE PASO, y no cuando vuelve la corrutina.
                    // Los cuatro primeros clics son la demostracion; del quinto en adelante el
                    // metronomo acompana al usuario, que ya esta en su turno. Es el instante
                    // contra el que se mide si entendio, y fijarlo al volver -con el turno ya
                    // terminado- es lo que daba -1 en las seis corridas medidas.
                    if (i == Demostrados) finDeLaDemostracion = Time.unscaledTime;

                    // Si ya lo logro, el clic deja de sonar: seguir marcando el pulso de un
                    // paso que el usuario ya aprobo retrasa el tutorial sin ensenar nada.
                    if (!Activo || guion.PasoActual != paso) yield break;

                    demostrador.Golpear(padDeEnsayo,
                        i < Demostrados ? HitIntensity.Medio : HitIntensity.Suave);
                }

                // El plazo del conductor ya no tiene nada que esperar: las ocho notas sonaron.
                pulso.CerrarVentana();
                break;
            }

            case PasoIntensidades intensidades:
            {
                eco = null;
                int nivel = intensidades.SiguienteQueFalta;
                if (nivel == 0) nivel = HitIntensity.Suave;
                yield return Demostrar1(padDeEnsayo, nivel);
                Marcar(padDeEnsayo);
                break;
            }
        }
    }

    /// Vuelca lo que haya si la aplicación se pausa o se cierra a medias.
    ///
    /// Sin esto, salir antes de terminar perdía el registro entero: ni evidencia de la medida
    /// 6 ni pista de en qué paso se atascó el usuario, que es justo el dato más útil cuando
    /// alguien abandona. Es la misma regla que ya siguen Scoreboard y FpsProbe.
    void OnApplicationPause(bool pausada) { if (pausada) VolcarSiHayAlgo(); }
    void OnApplicationQuit() => VolcarSiHayAlgo();

    bool volcado;

    /// Vuelca ya, sin esperar a OnApplicationQuit.
    ///
    /// LO LLAMA FlujoApp AL ENTRAR EN Saliendo. Con la cortinilla de por medio, entre que el
    /// usuario pide salir y el Quit() real pasan 2.3 segundos en los que Android puede matar el
    /// proceso, y OnApplicationQuit no se ejecuta cuando eso ocurre: se perderia el registro del
    /// tutorial justo en la salida limpia, que es la que mas veces va a ocurrir en QT.8.
    ///
    /// El guardia `volcado` hace que la llamada de OnApplicationQuit que viene despues no
    /// escriba un segundo archivo.
    public void VolcarAhora() => VolcarSiHayAlgo();

    void VolcarSiHayAlgo()
    {
        if (volcado || guion == null) return;
        CerrarTiempoDelPaso();
        Escribir(completado: false);
    }

    /// Le pasa el turno al juego. Idempotente del lado de ArranqueDePrueba.
    void SoltarElJuego()
    {
        if (juego != null) juego.Arrancar();
    }

    void Escribir(bool completado)
    {
        volcado = true;
        CerrarTiempoDelPaso();
        var v = RegistroTutorial.Construir(guion.Resultados, segundosPorPaso.ToArray(),
                                           completado, primerGolpe.Valores(),
                                           golpesCrudos.ToArray());
        string ruta = RegistroTutorial.Escribir(v);
        Debug.Log($"[Tutorial] {(completado ? "Terminado" : "Interrumpido")} tras " +
                  $"{v.segundosTotales:F1} s, {v.pasos.Length} pasos -> {ruta}", this);
    }

    void Cerrar()
    {
        CerrarTiempoDelPaso();
        Escribir(completado: true);

        // La marca es un archivo y no un PlayerPref, para que se pueda borrar con adb desde
        // fuera del visor. Ver ArranqueTutorial.
        try
        {
            System.IO.File.WriteAllText(ArranqueTutorial.RutaDeLaMarca,
                                        System.DateTime.Now.ToString("s"));
        }
        catch (System.IO.IOException e)
        {
            Debug.LogWarning($"[Tutorial] No pude escribir la marca: {e.Message}. El tutorial " +
                             "volvera a salir la proxima vez.");
        }

        guion = null;
        eco = null;
        SoltarElJuego();
        Terminado?.Invoke();
    }
}
