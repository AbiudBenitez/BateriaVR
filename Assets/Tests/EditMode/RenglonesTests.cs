using System.Linq;
using NUnit.Framework;

/// El reparto del rotulo en renglones. Cadenas: se prueba sin escena.
///
/// EXISTE POR UN REPORTE DEL VISOR: «el texto del tutorial es dificil de leer en una sola linea».
/// Lo que estas pruebas sujetan es que ninguna frase del tutorial vuelva a salir en una linea
/// larga, y que las cortas -las consignas, que se leen con el reloj del intento corriendo- no se
/// partan sin necesidad.
public class RenglonesTests
{
    static int MasLargo(string texto)
        => texto.Split('\n').Max(l => l.Length);

    static int Cuantos(string texto) => texto.Split('\n').Length;

    [Test]
    public void UnaConsignaCortaSeQuedaEnUnRenglon()
    {
        // Las consignas se leen mientras el reloj del intento corre: partirlas en tres renglones
        // de una palabra haria trabajar mas al que menos tiempo tiene.
        foreach (string consigna in new[] { "Toca la pieza", "Toca todas las piezas",
                                            "Sigue el ritmo", "Suave, medio y fuerte" })
            Assert.AreEqual(1, Cuantos(Renglones.Partir(consigna)),
                $"«{consigna}» se partio y cabe de sobra en un renglon.");
    }

    [Test]
    public void LasPresentacionesDelTutorialSalenEnDosOTresRenglones()
    {
        // Son las frases que motivaron esto: de 54 a 82 caracteres.
        var pasos = new PasoTutorial[]
        {
            new PasoPrimerGolpe(),
            new PasoRecorrerKit(new[] { "Bombo", "Tarola" }),
            new PasoSeguirPulso(notas: 8, aciertosNecesarios: 3, pieza: "Bombo"),
            new PasoIntensidades(),
        };

        foreach (var paso in pasos)
        {
            string partida = Renglones.Partir(TutorialRunner.PresentacionDe(paso));
            int n = Cuantos(partida);

            Assert.GreaterOrEqual(n, 2, $"La presentacion de {paso.Id} sigue en una sola linea:\n{partida}");
            Assert.LessOrEqual(n, 3, $"La presentacion de {paso.Id} salio en {n} renglones:\n{partida}");
            // UN POCO POR ENCIMA DEL UMBRAL ES CORRECTO, y el dato de abajo lo tenia mal: el
            // umbral de 28 decide SI se parte, no limita el renglon resultante. Entre un renglon
            // de 30 caracteres y un cuarto renglon que empuja el bloque sobre el kit, gana el de
            // 30. Lo que se corrige es el margen; lo que la prueba afirma -que no vuelva a salir
            // una linea larga- se cumple igual.
            Assert.LessOrEqual(MasLargo(partida), Renglones.PorRenglon + 4,
                $"Un renglon de {paso.Id} se fue muy por encima del ancho:\n{partida}");
        }
    }

    [Test]
    public void LaAperturaYElCierreTambienSeParten()
    {
        foreach (string frase in new[] { TutorialRunner.Apertura, TutorialRunner.Cierre })
        {
            string partida = Renglones.Partir(frase);
            Assert.GreaterOrEqual(Cuantos(partida), 2, $"Sigue en una linea:\n{partida}");
            Assert.LessOrEqual(MasLargo(partida), Renglones.PorRenglon + 4, partida);
        }
    }

    [Test]
    public void NingunRenglonPasaDelAnchoSalvoUnaPalabraMasLargaQueEl()
    {
        // Una palabra mas larga que el ancho no se corta por la mitad: «distintas:» partida en
        // «distin-/tas:» se lee peor que desbordando.
        string larga = Renglones.Partir("supercalifragilisticoespialidoso y ya");
        Assert.AreEqual("supercalifragilisticoespialidoso\ny ya", larga);
    }

    [Test]
    public void LosRenglonesSalenParejosYNoVoracES()
    {
        // EL REPARTO VORAZ ES LO QUE SE EVITA. Con el ancho de partida llenaria los primeros
        // renglones y dejaria el ultimo con lo que sobre; estrechando hasta el limite, los tres
        // salen parecidos. Un renglon lleno seguido de uno con una palabra se lee peor que tres
        // parejos, y es justo lo que produce el ajuste automatico de TextMeshPro.
        string partida = Renglones.Partir(
            "Puedes golpear con tres fuerzas distintas: suave, medio y fuerte. Prueba cada una.");

        var largos = partida.Split('\n').Select(l => l.Length).ToArray();
        Assert.AreEqual(3, largos.Length, partida);
        Assert.LessOrEqual(largos.Max() - largos.Min(), 10,
            $"Renglones de {string.Join(", ", largos)} caracteres:\n{partida}");
    }

    [Test]
    public void LosSaltosQueYaTraeLaFraseSeRespetanComoCortesDuros()
    {
        // EL CASO NORMAL, NO EL RARO: el rotulo compone «$"{n} de 4\n{frase}"». Si el reparto
        // mezclara la primera linea con la segunda, el numero del paso acabaria metido dentro de
        // la frase.
        string partida = Renglones.Partir("4 de 4\nPuedes golpear con tres fuerzas distintas.");

        Assert.AreEqual("4 de 4", partida.Split('\n')[0],
            "El numero del paso tiene que quedarse solo en su renglon.");
        Assert.GreaterOrEqual(Cuantos(partida), 3);
    }

    [Test]
    public void NoInventaNiPierdePalabras()
    {
        const string frase = "Ahora conoce el kit: toca todas las piezas, en el orden que quieras.";
        string partida = Renglones.Partir(frase);

        Assert.AreEqual(frase.Split(' ').Length,
                        partida.Split('\n', ' ').Count(t => t.Length > 0),
                        "El reparto cambio el numero de palabras.");
        Assert.AreEqual(frase.Replace(" ", ""), partida.Replace("\n", "").Replace(" ", ""),
                        "El reparto cambio las letras.");
    }

    [Test]
    public void NullYVacioNoRevientan()
    {
        Assert.IsNull(Renglones.Partir(null));
        Assert.AreEqual("", Renglones.Partir(""));

        // Una cadena de solo espacios sale vacia, no igual: el rotulo trata vacio y null de la
        // misma forma -se esconde-, asi que no hay nada que conservar. Este dato lo tenia mal yo.
        Assert.AreEqual("", Renglones.Partir("   "));
    }

    [Test]
    public void UnAnchoAbsurdoNoCuelgaNiPierdeTexto()
    {
        // Un ancho de cero o negativo es un ajuste equivocado, no una razon para perder el
        // rotulo entero ni para colgar el bucle que busca el ancho.
        const string frase = "Sigue el ritmo con la baqueta";
        Assert.AreEqual(frase, Renglones.Partir(frase, 1));
        Assert.AreEqual(frase, Renglones.Partir(frase, 0));
        Assert.AreEqual(frase, Renglones.Partir(frase, -5));
    }
}
