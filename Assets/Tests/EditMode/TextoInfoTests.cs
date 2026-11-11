using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// El extractor de la pantalla de información, contra los archivos REALES del proyecto.
///
/// POR QUÉ CONTRA LOS ARCHIVOS DE VERDAD Y NO CONTRA EJEMPLOS INVENTADOS. Lo que puede romperse
/// aquí no es la lógica: es que alguien reformatee un `ATRIBUCION.txt` y las marcas que el
/// extractor busca dejen de estar. Con ejemplos propios, estas pruebas seguirían verdes mientras
/// la aplicación deja de declarar una licencia. Hay ejemplos propios además, para los bordes.
///
/// Y LO QUE SE COMPRUEBA ES LO QUE LA LICENCIA EXIGE: que las tres licencias del proyecto -los
/// modelos CC BY del entorno, el kit CC BY-SA 3.0 y la música CC BY 4.0- lleguen a la pantalla.
public class TextoInfoTests
{
    static string Leer(string ruta)
    {
        var activo = AssetDatabase.LoadAssetAtPath<TextAsset>(ruta);
        if (activo == null) Assert.Ignore($"No existe {ruta}.");
        return activo.text;
    }

    static string[] Todos()
        => AssetDatabase.FindAssets("ATRIBUCION", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith("ATRIBUCION.txt"))
            .OrderBy(p => p)
            .ToArray();

    [Test]
    public void HayAlMenosDosArchivosDeAtribucion()
    {
        // Si alguien los junta en uno, esta prueba cae y hay que mirar que el panel siga
        // declarandolo todo. Si aparece un tercero, el panel tiene que recogerlo: lo exige la
        // prueba de escena.
        Assert.GreaterOrEqual(Todos().Length, 2,
            "Esperaba los ATRIBUCION.txt del entorno y de la musica.");
    }

    [Test]
    public void LaMusicaDeclaraSuLicenciaYSuAutor()
    {
        string c = TextoInfo.Creditos(Leer("Assets/Audio/Musica/ATRIBUCION.txt"));

        Assert.IsTrue(c.Contains("Kevin MacLeod"), $"Sin el autor:\n{c}");
        Assert.IsTrue(c.Contains("Maccary Bay"), $"Sin la obra:\n{c}");
        Assert.IsTrue(c.Contains("4.0"), $"Sin la version de la licencia:\n{c}");
    }

    [Test]
    public void ElEntornoDeclaraLosModelosCCBY()
    {
        // Los tres CC BY son los que EXIGEN atribucion; los CC0 se citan por buena practica y el
        // propio archivo lo dice. Si el extractor se dejara los CC BY, la aplicacion incumpliria.
        string c = TextoInfo.Creditos(Leer("Assets/Entorno/ATRIBUCION.txt"));

        foreach (string obra in new[] { "Stadium Seats", "Piano", "Drumkit" })
            Assert.IsTrue(c.Contains(obra), $"Falta «{obra}» en los creditos:\n{c}");

        Assert.IsTrue(c.Contains("3.0"), $"Sin la version de la licencia:\n{c}");
    }

    [Test]
    public void ElKitDePercusionLlegaAunqueNoTengaBloqueDeCreditos()
    {
        // ES EL CASO QUE OBLIGÓ A LEER TAMBIEN LAS LINEAS «LICENCIA:». El apartado del kit declara
        // su licencia y no escribe un bloque de creditos como los otros dos. Sin esa segunda
        // regla, el panel ensenaria las licencias del entorno y de la musica y se callaria la del
        // instrumento que suena en toda la aplicacion.
        string c = TextoInfo.Creditos(Leer("Assets/Entorno/ATRIBUCION.txt"));

        Assert.IsTrue(c.Contains("CC BY-SA 3.0") || c.Contains("ShareAlike"),
            $"La licencia del kit no llega a la pantalla:\n{c}");
        Assert.IsTrue(c.ToUpperInvariant().Contains("AVL"),
            $"No se dice de quien es el kit:\n{c}");
    }

    [Test]
    public void NingunaLineaSaleCortadaAMitadDeFrase()
    {
        // ESTE DEFECTO ESTUVO EN LA PANTALLA. Dos lineas LICENCIA: del archivo del entorno llevan
        // una nota detras de «--», y la de uno de los packs CONTINUA en la linea siguiente: el
        // panel mostraba «Standard Unity Asset Store EULA -- misma restriccion que el pack de» y
        // ahi se cortaba. Una pantalla de licencias con una frase a medias no se lee como un
        // detalle: se lee como que el programa esta roto.
        string c = TextoInfo.Creditos(Leer("Assets/Entorno/ATRIBUCION.txt"));

        Assert.IsFalse(c.Contains("--"), $"Quedo un comentario de archivo en la pantalla:\n{c}");
        foreach (string l in c.Split('\n'))
            Assert.IsFalse(l.TrimEnd().EndsWith(" de") || l.TrimEnd().EndsWith(" del")
                        || l.TrimEnd().EndsWith(" que") || l.TrimEnd().EndsWith(" la"),
                $"La linea «{l}» se corta a mitad de frase.");

        Assert.IsTrue(c.Contains("Standard Unity Asset Store EULA"),
            $"Se perdio la licencia de los packs del entorno:\n{c}");
    }

    [Test]
    public void NoSeCuelaLaDocumentacionTECNICA()
    {
        // Los archivos son largos a proposito: documentan tempo medido, centroides espectrales y
        // decisiones de importacion. Nada de eso lo exige una licencia, y en un visor son tres
        // pantallas de tablas que entierran lo que si hay que leer.
        string c = TextoInfo.Creditos(Leer("Assets/Audio/Musica/ATRIBUCION.txt"));

        Assert.IsFalse(c.Contains("79.98"), $"Se colo el tempo medido:\n{c}");
        Assert.IsFalse(c.Contains("autocorrelacion") || c.Contains("autocorrelación"),
            $"Se colo el metodo de medicion:\n{c}");
        Assert.Less(c.Split('\n').Length, 20, $"Demasiadas lineas para un visor:\n{c}");
    }

    [Test]
    public void LosDosArchivosJuntosSeSeparanConUnaLineaEnBlanco()
    {
        var textos = Todos().Select(Leer).ToArray();
        string junto = TextoInfo.Creditos(textos);

        Assert.IsTrue(junto.Contains("\n\n"), "Los bloques van pegados y se leen como uno.");
        foreach (string t in textos)
        {
            string suyo = TextoInfo.Creditos(t);
            if (string.IsNullOrEmpty(suyo)) continue;
            Assert.IsTrue(junto.Contains(suyo.Split('\n')[0]),
                "Juntar los archivos perdio el contenido de uno.");
        }
    }

    [Test]
    public void UnArchivoVacioOSinMarcasNoRompeNiInventa()
    {
        Assert.AreEqual("", TextoInfo.Creditos((string)null));
        Assert.AreEqual("", TextoInfo.Creditos(""));
        Assert.AreEqual("", TextoInfo.Creditos("Notas sueltas sin licencia ni creditos.\n"));
        Assert.AreEqual("", TextoInfo.Creditos(new string[0]));
    }

    [Test]
    public void UnArchivoNuevoConLasMarcasSeLeeSinTocarElCodigo()
    {
        // Es el caso que importa el dia que entre un paquete nuevo: basta que su ATRIBUCION.txt
        // siga el formato de los dos que ya hay.
        string inventado =
            "Paquete de prueba\n" +
            "=================\n" +
            "\n" +
            "Licencia: CC BY 9.9\n" +
            "\n" +
            "Texto de atribución para los créditos de la aplicación\n" +
            "------------------------------------------------------\n" +
            "\n" +
            "    \"Cosa\" por Alguien — ejemplo.org\n" +
            "\n" +
            "Datos tecnicos\n" +
            "--------------\n" +
            "\n" +
            "    no deberia salir\n";

        string c = TextoInfo.Creditos(inventado);
        Assert.IsTrue(c.Contains("Paquete de prueba — CC BY 9.9"), c);
        Assert.IsTrue(c.Contains("\"Cosa\" por Alguien — ejemplo.org"), c);
        Assert.IsFalse(c.Contains("no deberia salir"), c);
    }

    [Test]
    public void LaPantallaPoneLasAtribucionesAlFinalYCompletas()
    {
        string panel = TextoInfo.Panel("QUE ES", "QUIEN", "PARA QUE", "linea1\nlinea2");

        Assert.IsTrue(panel.StartsWith("QUE ES"), panel);
        Assert.IsTrue(panel.IndexOf("ATRIBUCIONES") > panel.IndexOf("PARA QUE"),
            "Las licencias van al final: quien abre INFO quiere saber que es el programa.");
        Assert.IsTrue(panel.EndsWith("linea2"), "Se recorto una linea de atribucion.");
    }

    [Test]
    public void SinAtribucionesLaPantallaNoInventaUnTituloVacio()
    {
        string panel = TextoInfo.Panel("QUE ES", null, null, "");
        Assert.AreEqual("QUE ES", panel,
            "Un encabezado ATRIBUCIONES sin nada debajo parece un error de pintado, y lo que "
            + "oculta es que no hay licencias declaradas.");
    }

    // ------------------------------------------------------- el enfoque que el equipo retiro

    [Test]
    public void LaPantallaNoAFIRMAElMarcoDeRehabilitacionMotriz()
    {
        // EL EQUIPO RETIRO ESE MARCO antes del corte de medio curso y se quedo con el emocional,
        // porque sin terapeuta y sin medidas clinicas la parte motriz no se puede sostener. La
        // decision esta anotada; lo que no se hizo fue aplicarla, y esta pantalla la contradecia
        // EN EL PRODUCTO: es lo que lee quien se pone el visor.
        //
        // El texto vivia en dos campos serializados de la escena, donde ningun diff lo ensena y
        // ninguna prueba lo mira. Ahora vive en TextoInfo y esta prueba lo vigila.
        string texto = TextoInfo.QueEs + "\n" + TextoInfo.ParaQue;
        string plano = texto.ToLowerInvariant();

        foreach (string palabra in TextoInfo.MarcoRetirado)
            Assert.IsFalse(plano.Contains(palabra.ToLowerInvariant()),
                $"La pantalla de informacion dice «{palabra}». Ese marco se retiro: sin "
                + "terapeuta ni medidas clinicas no se puede afirmar. Quedan ocho documentos "
                + "que todavia lo dicen, y de ahi es de donde volveria.");
    }

    [Test]
    public void LaPantallaDICEQueNoMideSalud()
    {
        // NO BASTA CON CALLARSE LO QUE NO SE PUEDE AFIRMAR. Una bateria presentada como
        // «terapeutica» en un proyecto sin terapeuta invita a leer un beneficio clinico que
        // nadie midio. Decirlo en voz alta cuesta una linea y es lo que separa un alcance
        // recortado de una promesa que no se cumple.
        string plano = TextoInfo.ParaQue.ToLowerInvariant();

        Assert.IsTrue(plano.Contains("no mide tu salud"), TextoInfo.ParaQue);
        Assert.IsTrue(plano.Contains("sustituye"), TextoInfo.ParaQue);
    }

    [Test]
    public void LaPantallaCabeEnElPanelConLosValoresDeLaEscena()
    {
        // EL TEXTO Y EL TAMANO DEL PANEL SE DECIDEN EN SITIOS DISTINTOS, y por ahi entro el
        // defecto que se reporto como «muy a la izquierda y muy pequeno»: el rect estaba
        // calculado para un cuerpo catorce veces mayor que el que acabo puesto. Esta prueba
        // cierra el circulo: con el cuerpo y la columna del panel, el texto entero ocupa un
        // bloque que todavia cabe delante del jugador.
        string panel = TextoInfo.Panel(TextoInfo.QueEs, "Equipo", TextoInfo.ParaQue,
                                       "Obra — Autor — CC BY 4.0");

        int renglones = MedidaDeTexto.RenglonesQueOcupa(panel, 60);
        float alto = MedidaDeTexto.AltoDeBloque(0.26f, renglones);

        Assert.Less(alto, 1.6f,
            $"{renglones} renglones dan {alto:F2} m de alto. A 1.2 m del jugador, mas de metro "
            + "y medio ya no se lee sin mover la cabeza arriba y abajo: ahi lo que toca es "
            + "paginar la pantalla, no seguir subiendo el alto.");
    }

    [Test]
    public void LaPantallaREALSeAbreLejosDeLosPadsYSinEncogerLaLetra()
    {
        // ES LA PRUEBA QUE DECIDE SI HAY QUE PAGINAR, y corre contra los archivos de verdad
        // porque la atribucion crece cada vez que entra un paquete nuevo.
        //
        // Dos limites tiran en sentidos opuestos. El bloque tiene que abrirse LO BASTANTE LEJOS
        // para que su pie no caiga donde esta la fila de pads del menu -eso es lo que se reporto:
        // «el pad de menu tapaba un poco la info de hasta abajo»-, y NO MAS LEJOS del punto en
        // que la letra baja del angulo que se valido en el visor. Mientras los dos se puedan
        // cumplir, no hace falta paginar. El dia que no, esta prueba cae con el numero.
        string panel = TextoInfo.Panel(TextoInfo.QueEs, "Equipo", TextoInfo.ParaQue,
                                       TextoInfo.Creditos(Todos().Select(Leer)));

        int renglones = MedidaDeTexto.RenglonesQueOcupa(panel, 60);
        float alto = MedidaDeTexto.AltoDeBloque(0.26f, renglones + 1);
        float distancia = Mirador.DistanciaQueDespeja(alto);
        float techo = MedidaDeTexto.DistanciaMaximaLegible(0.26f);

        Assert.LessOrEqual(distancia, techo,
            $"La atribucion va por {renglones} renglones: {alto:F2} m de bloque, que pide "
            + $"abrirse a {distancia:F2} m para despejar los pads, y el techo legible con cuerpo "
            + $"0.26 es {techo:F2} m. Ya no caben las dos cosas: toca PAGINAR la pantalla (punto "
            + "3 de docs/PENDIENTE.md), no alejarla mas ni subir el cuerpo.");
    }
}
