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
    float inicioDelPaso;
    PasoTutorial pasoCronometrandose;
    int pasosCronometrados;
    Coroutine enCurso;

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
            // Ya se avisó en Awake. Arrancar a medias dejaría al usuario esperando ante una
            // escena que no va a hacer nada; y si el juego quedó esperando señal, hay que
            // soltarlo o nadie lo arranca nunca.
            SoltarElJuego();
            Terminado?.Invoke();
            return;
        }

        var nombres = new string[pads.Length];
        for (int i = 0; i < pads.Length; i++) nombres[i] = pads[i].NombrePieza;

        guion = new GuionTutorial(new PasoTutorial[]
        {
            new PasoPrimerGolpe(),
            new PasoRecorrerKit(nombres),
            new PasoSeguirPulso(notas: 4, aciertosNecesarios: 3),
            new PasoIntensidades(),
        });

        segundosPorPaso.Clear();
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
        var veredicto = eco != null
            ? eco.Juzgar(hit.ImpactDsp)
            : HitJudge.Veredicto.Perfect;

        var paso = guion.PasoActual;
        int antes = paso != null ? paso.Progreso : 0;

        guion.Registrar(new GolpeTutorial(hit.Pad.NombrePieza, hit.Intensidad, veredicto));

        // EL PLAZO SE REINICIA AL AVANZAR, no al golpear. Quien va lento pero acertando no
        // debe perder el intento a mitad: tocar siete piezas con calma pasa de ocho segundos
        // con facilidad. Y quien machaca el mismo pad sin entender no avanza, asi que el
        // plazo le sigue corriendo y agota los tres intentos como debe.
        if (plazoActual != null && paso != null && paso.Progreso > antes)
            plazoActual.Avance();
    }

    /// Qué dice el rótulo en cada paso. Tres o cuatro palabras: no explican el juego,
    /// enmarcan qué hacer con lo que se acaba de ver.
    static string FraseDe(PasoTutorial paso)
    {
        switch (paso)
        {
            case PasoPrimerGolpe _:  return "Imita lo que veas";
            case PasoRecorrerKit _:  return "Golpea todas las piezas";
            case PasoSeguirPulso _:  return "Sigue el pulso";
            case PasoIntensidades _: return "Suave, medio y fuerte";
            default:                 return null;
        }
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
        float hastaElContacto = fantasma.Duracion - 0.12f;   // el apoyo va tras el golpe
        if (hastaElContacto > 0f) yield return new WaitForSeconds(hastaElContacto);

        ultimoDsp = demostrador.Golpear(pad, intensidad);
        yield return animacion;
    }

    void Marcar(DrumPad pad)
    {
        if (destello != null) destello.Marcar(pad, true);
    }

    /// Anota el tiempo del paso que acaba de terminar, si quedaba alguno por anotar.
    void CerrarTiempoDelPaso()
    {
        if (guion == null) return;
        int cerrados = guion.Resultados.Length;
        while (pasosCronometrados < cerrados)
        {
            segundosPorPaso.Add(Time.unscaledTime - inicioDelPaso);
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
        if (rotulo != null)
        {
            int n = NumeroDe(paso);
            string frase = FraseDe(paso);

            if (esPasoNuevo && n > 0)
            {
                // El cierre del paso ANTERIOR. Se dice aquí y no al cerrarlo porque aquí es
                // donde hay una pausa en la que cabe.
                if (n > 1)
                {
                    rotulo.Mostrar(Felicitaciones[felicitacion++ % Felicitaciones.Length]);
                    yield return new WaitForSeconds(1.2f);
                }
                rotulo.Mostrar($"{n} de 4\n{frase}");
                yield return new WaitForSeconds(1.5f);
            }
            else if (!esPasoNuevo)
            {
                // Es un reintento. Ni felicitación ni número: solo se repite la consigna.
                rotulo.Mostrar($"{Seguimos}\n{frase}");
                yield return new WaitForSeconds(1.0f);
            }

            rotulo.Mostrar(frase);
        }

        Traza.Anota($"demostrando {paso.Id}");
        yield return DemostrarYEsperar(paso);
    }

    /// El cierre del tutorial.
    IEnumerator Despedir()
    {
        if (rotulo != null)
        {
            rotulo.Mostrar("¡Listo!");
            yield return new WaitForSeconds(1.2f);
            rotulo.Mostrar("Vamos a tocar");
            yield return new WaitForSeconds(1.2f);
            rotulo.Mostrar(null);
        }
        Cerrar();
    }

    IEnumerator DemostrarYEsperar(PasoTutorial paso)
    {
        yield return Demostrar(paso);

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
                // Cuatro golpes a 60 BPM: un segundo entre cada uno. Es el tempo al que
                // desciende el protocolo del acta, y es lento a propósito.
                //
                // Se ANOTA el instante real en que suena cada uno —el que devuelve Golpear, no
                // uno calculado— y se espera al usuario un compás después. Suponer el instante
                // metería en la medición de ritmo justo la deriva que la medición busca.
                const double Segundo = 1.0;
                const double Compas = 4.0;

                var esperados = new double[4];
                float caida = fantasma != null ? fantasma.Duracion : 0f;
                for (int i = 0; i < 4; i++)
                {
                    yield return Demostrar1(padDeEnsayo, HitIntensity.Medio);
                    esperados[i] = ultimoDsp + Compas;
                    // Lo que queda del segundo tras la caída de la baqueta. Si la baqueta
                    // tardara más que el intervalo, el pulso se deformaría y el paso enseñaría
                    // un ritmo que no es el que luego se juzga.
                    float resto = (float)Segundo - caida;
                    if (resto > 0f) yield return new WaitForSeconds(resto);
                }

                eco = new EcoRitmico(esperados, ventanaPerfectMs, ventanaGoodMs);
                Marcar(padDeEnsayo);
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
        var v = RegistroTutorial.Construir(guion.Resultados, segundosPorPaso.ToArray(),
                                           completado);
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
