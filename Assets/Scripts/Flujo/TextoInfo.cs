using System.Collections.Generic;
using System.Text;

/// Saca de un archivo de atribución lo que hay que mostrar en la aplicación.
///
/// NO SE COPIA LA LISTA DE LICENCIAS AL PANEL. Copiada serían dos listas que alguien tendría que
/// recordar mantener iguales, y la que estaría mal es justo la que incumple la licencia. Los
/// `ATRIBUCION.txt` son la obligación legal y la única fuente; esto solo elige qué parte de ellos
/// cabe en un visor.
///
/// LOS ARCHIVOS SON LARGOS A PROPÓSITO —236 y 60 líneas— porque documentan además decisiones
/// técnicas: qué permite cada licencia, qué muestras se usan, por qué esa pista y no otra. Nada
/// de eso va en el panel. Lo que va es lo que la licencia EXIGE: obra, autor, licencia y fuente.
///
/// SE BUSCA POR MARCAS QUE LOS ARCHIVOS YA TIENEN, no por números de línea:
///
///   · el bloque sangrado que sigue a «créditos de la aplicación», que los dos archivos ya
///     escriben precisamente para esto;
///   · y cada línea `LICENCIA:` con el título de la sección a la que pertenece, que es cómo
///     aparece el kit de percusión: su apartado no tiene bloque de créditos, solo la licencia.
///
/// Si alguien reformatea un archivo y las marcas dejan de estar, el panel se queda corto. Por eso
/// hay una prueba que corre el extractor contra los archivos REALES y exige encontrar las tres
/// licencias: es el único sitio donde un cambio de formato se puede notar antes de incumplir.
public static class TextoInfo
{
    const string MarcaDeCreditos = "créditos de la aplicación";

    /// Sangría con la que los archivos escriben los bloques de crédito.
    const int Sangria = 4;

    /// Qué es esto, tal y como lo dice la pantalla de información.
    ///
    /// ESTE TEXTO NO VIVE EN LA ESCENA, Y ESO ES PARTE DEL ARREGLO. Estaba en dos campos
    /// serializados de `PanelInfo`, así que lo que la aplicación afirma sobre sí misma vivía
    /// dentro del `.unity`: no sale en ningún diff, no lo revisa nadie y ninguna prueba lo mira.
    /// Decía «Ejercita coordinación óculo-manual y rango de alcance» y «el terapeuta gradúa la
    /// dificultad» MESES DESPUÉS de que el equipo retirara el marco de rehabilitación motriz
    /// —antes del corte de medio curso— y se quedara con el emocional.
    ///
    /// La decisión está anotada en el `CLAUDE.md` del repositorio de documentación, bajo el
    /// título «DEUDA: el enfoque del proyecto cambió y los documentos no». Esta pantalla era el
    /// único sitio donde esa deuda se veía EN EL PRODUCTO, y es el peor de todos: es lo que lee
    /// quien se pone el visor, incluida la docente.
    ///
    /// LO QUE SE PUEDE AFIRMAR Y LO QUE NO. Sin terapeuta en el proyecto y sin medidas clínicas,
    /// el beneficio motriz no se sostiene. Lo que sí se mide —si alguien toca a tiempo— es una
    /// observación de ejecución musical y no necesita respaldo clínico. El texto dice eso y nada
    /// más, y dice en voz alta lo que no hace.
    public const string QueEs =
        "BATERÍA VIRTUAL\n" +
        "Una batería que se toca de verdad en realidad virtual: siete piezas, " +
        "al alcance de los brazos.";

    /// Para qué sirve. Enfoque emocional, y sin prometer nada clínico. Ver `QueEs`.
    public const string ParaQue =
        "PARA QUÉ SIRVE\n" +
        "Para tocar y desahogarse. Golpear con ritmo descarga tensión, y la música da a dónde " +
        "ir cuando uno no sabría por dónde empezar.\n" +
        "No mide tu salud ni sustituye a un terapeuta: lo que mide es si tocas a tiempo.";

    /// Las palabras del marco que el equipo retiró.
    ///
    /// ESTÁN AQUÍ PARA QUE UNA PRUEBA LAS BUSQUE. El enfoque no va a volver por mala fe: volvería
    /// porque alguien copie el texto de uno de los ocho documentos que todavía lo afirman.
    public static readonly string[] MarcoRetirado =
    {
        "óculo-manual", "oculo-manual", "rango de alcance", "terapeuta gradúa",
        "rehabilitación motriz", "amplitud de movimiento",
    };

    /// Lo que hay que mostrar de un archivo de atribución. Cadena vacía si no encuentra nada.
    public static string Creditos(string archivo)
    {
        if (string.IsNullOrEmpty(archivo)) return "";

        string[] lineas = archivo.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var salida = new List<string>();

        foreach (string l in Licencias(lineas)) salida.Add(l);
        foreach (string l in BloqueDeCreditos(lineas))
            if (!salida.Contains(l)) salida.Add(l);

        return string.Join("\n", salida.ToArray());
    }

    /// Junta los créditos de varios archivos, en el orden en que llegan.
    ///
    /// Los separa con una línea en blanco y se salta los vacíos: un archivo del que no se saca
    /// nada no debe dejar un hueco que parezca un error de pintado.
    public static string Creditos(IEnumerable<string> archivos)
    {
        var sb = new StringBuilder();
        if (archivos == null) return "";

        foreach (string a in archivos)
        {
            string c = Creditos(a);
            if (string.IsNullOrEmpty(c)) continue;
            if (sb.Length > 0) sb.Append("\n\n");
            sb.Append(c);
        }
        return sb.ToString();
    }

    /// La pantalla entera, en el orden que exige la licencia: primero qué es esto, y las
    /// atribuciones al final pero COMPLETAS.
    ///
    /// Al final y no al principio porque quien abre INFO quiere saber qué es el programa; las
    /// licencias son obligación hacia los autores, no información para el usuario. Lo que no se
    /// puede es recortarlas para que quepan: una atribución a medias es una atribución que
    /// incumple.
    public static string Panel(string queEs, string quien, string paraQue, string creditos)
    {
        var sb = new StringBuilder();
        Parrafo(sb, queEs);
        Parrafo(sb, quien);
        Parrafo(sb, paraQue);

        if (!string.IsNullOrEmpty(creditos))
        {
            Parrafo(sb, "ATRIBUCIONES");
            sb.Append(creditos.Trim());
        }

        return sb.ToString();
    }

    static void Parrafo(StringBuilder sb, string texto)
    {
        if (string.IsNullOrEmpty(texto)) return;
        if (sb.Length > 0) sb.Append("\n\n");
        sb.Append(texto.Trim());
    }

    /// Cada línea `LICENCIA:` con el título de su sección: «TÍTULO — licencia».
    ///
    /// Es la que recoge el kit de percusión, cuyo apartado declara la licencia y no tiene bloque
    /// de créditos. Sin esto, el panel enseñaría las licencias del entorno y de la música y se
    /// callaría la del instrumento que suena en toda la aplicación.
    static List<string> Licencias(string[] lineas)
    {
        var salida = new List<string>();
        string titulo = null;

        for (int i = 0; i < lineas.Length; i++)
        {
            string l = lineas[i].Trim();

            // Un título es una línea con una fila de '=' justo debajo. Los dos archivos marcan
            // así sus apartados, y el del kit lleva además una fila encima.
            if (i + 1 < lineas.Length && EsSubrayado(lineas[i + 1], '=') && l.Length > 0
                && !EsSubrayado(lineas[i], '='))
                titulo = l;

            int dos = Declaracion(l);
            if (dos < 0) continue;

            string licencia = SinComentario(l.Substring(dos + 1));
            if (licencia.Length == 0) continue;

            salida.Add(titulo != null ? $"{titulo} — {licencia}" : licencia);
        }

        return salida;
    }

    /// Quita el comentario que los archivos escriben tras «--» en la línea de la licencia.
    ///
    /// SIN ESTO EL PANEL SALÍA CORTADO A MITAD DE FRASE. Dos de las líneas `LICENCIA:` llevan una
    /// nota detrás —«-- NO es CC0 ni CC BY», «-- misma restriccion que el pack de bosque»— y la
    /// segunda SIGUE en la línea de abajo, así que el panel mostraba «...misma restriccion que el
    /// pack de» y ahí se quedaba. Lo que la licencia exige es su nombre; la nota es para quien
    /// lea el archivo.
    static string SinComentario(string texto)
    {
        int corte = texto.IndexOf("--");
        return (corte >= 0 ? texto.Substring(0, corte) : texto).Trim();
    }

    /// Si la línea declara una licencia, devuelve dónde está sus dos puntos. Si no, -1.
    static int Declaracion(string linea)
    {
        int dos = linea.IndexOf(':');
        if (dos <= 0) return -1;

        string etiqueta = linea.Substring(0, dos).Trim().ToLowerInvariant();
        return etiqueta == "licencia" ? dos : -1;
    }

    /// Las líneas sangradas que siguen a la marca de créditos, hasta el siguiente apartado.
    static List<string> BloqueDeCreditos(string[] lineas)
    {
        var salida = new List<string>();
        int desde = -1;

        for (int i = 0; i < lineas.Length; i++)
            if (lineas[i].ToLowerInvariant().Contains(MarcaDeCreditos)) { desde = i + 1; break; }

        if (desde < 0) return salida;

        for (int i = desde; i < lineas.Length; i++)
        {
            // Un apartado nuevo cierra el bloque: es una línea con '=' o '-' debajo. Sin este
            // corte, el panel seguiría leyendo los datos técnicos medidos, que son tres pantallas
            // de tablas que no obliga ninguna licencia.
            if (i + 1 < lineas.Length && lineas[i].Trim().Length > 0
                && (EsSubrayado(lineas[i + 1], '-') || EsSubrayado(lineas[i + 1], '=')))
                break;

            if (!Sangrada(lineas[i])) continue;      // la prosa entre bloques no va al panel
            salida.Add(lineas[i].Trim());
        }

        return salida;
    }

    static bool Sangrada(string linea)
    {
        if (linea.Length < Sangria) return false;
        for (int i = 0; i < Sangria; i++)
            if (linea[i] != ' ') return false;
        return linea.Trim().Length > 0;
    }

    /// Si la línea es una fila del mismo carácter: «=====» o «-----».
    static bool EsSubrayado(string linea, char c)
    {
        string t = linea.Trim();
        if (t.Length < 3) return false;
        foreach (char x in t)
            if (x != c) return false;
        return true;
    }
}
