using System;
using System.Collections.Generic;
using UnityEngine;

/// Dónde va cada pieza del kit, según cuántas piezas pida la canción.
///
/// VIVE EN EL ENSAMBLADO DE RUNTIME, no en el de Editor, aunque hoy su único consumidor sea
/// `ConstruirKit`. La recolocación por canción ocurre en el visor y necesita la misma tabla; dos
/// copias de las mismas coordenadas se desincronizan, y ese es el defecto que costó cinco
/// semanas de presupuesto desalineado en el repositorio de gestión: la misma cifra escrita en
/// dos sitios.
///
/// LA DISPOSICIÓN NO ES ESTÉTICA, PERO YA NO SE JUSTIFICA COMO SE JUSTIFICABA. Los radios
/// distintos —las piezas más tocadas cerca, los acentos lejos— se eligieron cuando el acta
/// medía «coordinación óculo-manual y rango de alcance»: un arco de distancia constante no
/// ejercita el rango. El equipo RETIRÓ ese marco antes del corte de medio curso y se quedó con
/// el emocional, porque sin terapeuta y sin medidas clínicas la parte motriz no se sostiene.
///
/// LAS COORDENADAS SE QUEDAN IGUAL, y no por inercia:
///
///   · es como está puesta una batería de verdad —lo más tocado al alcance, los platillos
///     arriba y fuera—, que es lo que la medida de éxito 6 pide: reconocer sin instrucción;
///   · es la única disposición medida sin solapes entre los siete pads (ver abajo);
///   · y tocarla obliga a remedir la latencia, que es la medida 4 y la única ganada con margen.
///
/// Lo que NO se puede seguir diciendo es que alguien gradúe con esto una dificultad terapéutica.
/// Lo que se mide es si el jugador toca a tiempo, que es una observación de ejecución musical.
///
/// LA ALTURA ES LO QUE HACE QUE QUEPAN LAS SIETE. La primera versión puso seis piezas a la
/// misma altura en un arco de ±65° y las cinco parejas adyacentes SE SOLAPABAN —Tarola y Bombo
/// por 8 cm—: un golpe en la zona compartida disparaba los dos pads, o sea dos piezas de un
/// solo golpe, que rompe justo el criterio de «cada golpe se registra con su pieza». Los
/// platillos arriba, como en una batería real, separan en la tercera dimensión lo que en planta
/// está cerca. Con eso el arco se cerró a ±60°, el alcance bajó a 0.40–0.62 m y los pads
/// quedaron MÁS grandes que antes: el radio de 0.15 m nunca fue el problema.
///
/// LO QUE IMPORTA NO ES LA ALTURA DE CADA PIEZA, SINO EL RECORRIDO VERTICAL DEL CONJUNTO. La
/// disposición anterior abarcaba 43° de elevación: con la mirada en la tarola, el crash quedaba
/// 37° por encima y en la práctica no se veía. No era que el crash estuviera alto, era que el
/// kit estaba demasiado estirado en vertical. Esta baja a 18.4° —el crash queda a 16° de la
/// tarola, dentro del mismo campo de visión—, y el precio es un arco de ±79° con los extremos
/// casi de lado. Se acepta porque girar la cabeza es natural y levantarla con
/// un visor puesto no lo es.
///
/// NO SE PUDO HACER MÁS COMPACTO CON SIETE. Siete pads de 30 cm de diámetro en 70 cm de alcance
/// no caben sin usar la altura para separarlos. Se barrieron ángulos, radios y alturas con pads de
/// 0.15, 0.13 y 0.11 m, y también con radios distintos por pieza. Con los pads actuales, 18.4°
/// es el mínimo que existe. Bajarlos a 0.11 m daría 9.6°, pero serían blancos un 46 % más
/// pequeños en área y eso contaminaría la precisión que mide la medida de éxito 9.
///
/// CON CUATRO O MENOS, EL PROBLEMA DESAPARECE. Caben en una sola fila, a un radio y una altura,
/// con CERO recorrido vertical: el kit entero dentro del campo de visión. Las cuatro pistas de
/// práctica que existen piden dos piezas —Bombo y Tarola—, así que es el caso normal y no el
/// excepcional. De cinco en adelante se conserva la disposición de siete: en una fila el arco
/// llega a ±76° y vuelve el problema de los extremos de lado, y fingir una mejora que no existe
/// no sirve de nada.
public static class DisposicionKit
{
    /// Radio útil del pad del kit. NO SE CAMBIA: `PadVisual` lo sincroniza con `ArmDistance`,
    /// moverlo mueve el plano armado y obliga a remedir la latencia —la medida de éxito 4, la
    /// única ganada con margen— y encoger el blanco contamina la precisión de la medida 9.
    public const float RadioDelPad = 0.15f;

    /// Holgura mínima exigida entre los BORDES de dos pads. Por debajo de esto un golpe puede
    /// caer dentro de dos a la vez.
    public const float HolguraMinima = 0.02f;

    /// Distancia mínima entre centros de dos pads adyacentes: 0.320 m.
    public const float SeparacionMinima = RadioDelPad * 2f + HolguraMinima;

    /// Hasta cuántas piezas caben en una sola fila.
    public const int MaximoEnUnaFila = 4;

    public const float RadioEnUnaFila = 0.50f;
    public const float AlturaEnUnaFila = 0.76f;

    /// Paso angular de la fila compacta. La cuerda a 0.50 m es 2·0.50·sen(19°) = 0.326 m, sobre
    /// los 0.320 exigidos. El mínimo exacto sería 37.33°; se usa 38 para no quedarse en el filo.
    public const float PasoEnUnaFila = 38f;

    /// Un sitio del kit: la pieza y dónde va.
    public struct Puesto
    {
        public string Pieza;
        public float Grados;    // respecto al frente; positivo a la derecha
        public float Radio;     // metros desde el XR Origin
        public float Altura;    // metros

        public override string ToString()
            => $"{Pieza} ({Grados:F0}°, {Radio:F2} m, {Altura:F2} m)";
    }

    /// El kit de izquierda a derecha. ESTE ORDEN NUNCA CAMBIA, y cualquier subconjunto lo
    /// respeta: si el bombo apareciera a la izquierda en una canción y a la derecha en otra,
    /// cada pista pediría reaprender el kit.
    public static readonly string[] Orden =
        { "Crash", "HiHat", "TomAlto", "Tarola", "Bombo", "Platillo", "TomBajo" };

    /// Las siete piezas. Es la tabla que `ConstruirKit` usaba, con sus ángulos medidos.
    ///
    /// Elevaciones desde los ojos, a 1.55 m:
    ///     Crash −41.5 · HiHat y Platillo −39.2 · TomBajo −52.8
    ///     TomAlto, Tarola y Bombo −57.7
    public static Puesto[] Completa()
    {
        return new[]
        {
            new Puesto { Pieza = "Crash",    Grados = -79f, Radio = 0.60f, Altura = 1.02f },
            new Puesto { Pieza = "HiHat",    Grados = -47f, Radio = 0.60f, Altura = 1.06f },
            new Puesto { Pieza = "TomAlto",  Grados = -39f, Radio = 0.50f, Altura = 0.76f },
            // La tarola es la más tocada y va al frente: es el centro del kit, no una pieza más.
            new Puesto { Pieza = "Tarola",   Grados =   0f, Radio = 0.50f, Altura = 0.76f },
            new Puesto { Pieza = "Bombo",    Grados =  39f, Radio = 0.50f, Altura = 0.76f },
            new Puesto { Pieza = "Platillo", Grados =  47f, Radio = 0.60f, Altura = 1.06f },
            new Puesto { Pieza = "TomBajo",  Grados =  79f, Radio = 0.60f, Altura = 0.76f },
        };
    }

    /// La disposición para las piezas que pida una canción, en el orden del kit.
    ///
    /// Con `MaximoEnUnaFila` o menos, una sola fila centrada en el frente con `PasoEnUnaFila`
    /// entre adyacentes. Con más, las entradas de `Completa` que correspondan, tal cual.
    ///
    /// Una pieza que no está en `Orden` se queja CON SU NOMBRE: un beatmap que nombra una pieza
    /// desconocida es un defecto, y descartarla en silencio dejaría una nota sin pad al que
    /// viajar. Las repetidas se cuentan una vez.
    public static Puesto[] Para(IEnumerable<string> piezas)
    {
        string[] ordenadas = EnOrdenDelKit(piezas);
        int n = ordenadas.Length;
        var puestos = new Puesto[n];

        if (n <= MaximoEnUnaFila)
        {
            for (int i = 0; i < n; i++)
            {
                puestos[i] = new Puesto
                {
                    Pieza = ordenadas[i],
                    Grados = (i - (n - 1) / 2f) * PasoEnUnaFila,
                    Radio = RadioEnUnaFila,
                    Altura = AlturaEnUnaFila,
                };
            }

            return puestos;
        }

        Puesto[] completa = Completa();
        int siguiente = 0;
        for (int i = 0; i < completa.Length; i++)
        {
            if (completa[i].Pieza != ordenadas[siguiente])
                continue;

            puestos[siguiente] = completa[i];
            siguiente++;
            if (siguiente == n)
                break;
        }

        return puestos;
    }

    /// Las piezas ordenadas según `Orden`, sin repetir. Se queja igual ante una desconocida.
    public static string[] EnOrdenDelKit(IEnumerable<string> piezas)
    {
        var pedidas = new HashSet<string>();
        foreach (string pieza in piezas)
        {
            if (Array.IndexOf(Orden, pieza) < 0)
                throw new ArgumentException($"Pieza desconocida: '{pieza}'.", nameof(piezas));

            pedidas.Add(pieza);
        }

        var ordenadas = new List<string>(pedidas.Count);
        foreach (string pieza in Orden)
        {
            if (pedidas.Contains(pieza))
                ordenadas.Add(pieza);
        }

        return ordenadas.ToArray();
    }

    /// Posición en el mundo de un puesto, con el `XR Origin` en (0,0,0).
    ///
    /// Es la misma cuenta que hacía `ConstruirKit`: la distancia que importa es la que separa el
    /// pad del `XR Origin`, no la posición del pad sola. Dejar el origen en cero y colocar los
    /// pads relativos fue lo que resolvió el pad que quedaba a 1.43 m.
    public static Vector3 Centro(in Puesto p)
    {
        float rad = p.Grados * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(rad) * p.Radio, p.Altura, Mathf.Cos(rad) * p.Radio);
    }
}
