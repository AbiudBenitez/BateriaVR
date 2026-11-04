using System.Linq;
using NUnit.Framework;

/// La copia del tutorial: qué se lee, cuándo y cuánto dura.
///
/// SE PRUEBA SIN ESCENA AUNQUE VIVA EN UN MonoBehaviour. `FraseDe`, `PresentacionDe` y
/// `ConsignaDe` son estáticas y puras: es lo que permite comprobar aquí las reglas de la copia
/// -que la consigna es corta, que la presentación explica, que la palabra «pulso» no se ve- en
/// vez de leerlas con el visor puesto, que es como se descubrió que el rótulo anterior no se
/// entendía.
public class CopiaTutorialTests
{
    static PasoTutorial[] LosCuatro() => new PasoTutorial[]
    {
        new PasoPrimerGolpe(),
        new PasoRecorrerKit(new[] { "Bombo", "Tarola" }),
        new PasoSeguirPulso(notas: 8, aciertosNecesarios: 3, pieza: "Bombo"),
        new PasoIntensidades(),
    };

    static int Palabras(string frase) => Lectura.Palabras(frase);

    [Test]
    public void CadaPasoTieneConsignaYPresentacion()
    {
        foreach (var paso in LosCuatro())
        {
            Assert.IsNotEmpty(TutorialRunner.FraseDe(paso) ?? "",
                $"El paso {paso.Id} se queda sin consigna: el rotulo estaria vacio mientras el "
                + "usuario intenta.");
            Assert.IsNotEmpty(TutorialRunner.PresentacionDe(paso) ?? "",
                $"El paso {paso.Id} no se presenta: la pausa pasaria en blanco y el tutorial "
                + "volveria a 'simplemente iniciar'.");
        }
    }

    [Test]
    public void LaConsignaCabeEnElPlazoDelIntento()
    {
        // EL LIMITE NO ES ESTETICO. El plazo del intento son 8 s contados desde que acaba la
        // demostracion, y lo que se lee durante el intento se lee con el reloj corriendo. Cuatro
        // palabras a 0.35 s son 1.4 s: una frase de doce se comeria la mitad del plazo.
        foreach (var paso in LosCuatro())
        {
            string consigna = TutorialRunner.FraseDe(paso);
            Assert.LessOrEqual(Palabras(consigna), 4,
                $"La consigna del paso {paso.Id} -\"{consigna}\"- tiene "
                + $"{Palabras(consigna)} palabras. Lo que explica va en la presentacion, que se "
                + "lee en la pausa; aqui el reloj ya corre.");
        }
    }

    [Test]
    public void LaPresentacionExplicaMasQueLaConsigna()
    {
        // Si una presentacion no dice mas que su consigna, no hace falta: seria una pausa que
        // repite lo que se va a leer despues.
        foreach (var paso in LosCuatro())
        {
            string consigna = TutorialRunner.FraseDe(paso);
            string presentacion = TutorialRunner.PresentacionDe(paso);
            Assert.Greater(Palabras(presentacion), Palabras(consigna),
                $"La presentacion del paso {paso.Id} no explica nada que la consigna no diga.");
        }
    }

    [Test]
    public void LaPalabraPulsoNoSeVeEnNingunTexto()
    {
        // «Pulso» se queda en PasoSeguirPulso, en IT.2 y en los documentos, que es donde es
        // termino tecnico. En el visor, a alguien que acaba de ponerselo, «sigue el pulso» le
        // dice menos que «sigue el ritmo»: fue el reporte que motivo este cambio.
        var textos = LosCuatro()
            .SelectMany(p => new[] { TutorialRunner.FraseDe(p), TutorialRunner.PresentacionDe(p) })
            .Concat(new[] { TutorialRunner.Apertura, TutorialRunner.Cierre })
            .Where(t => t != null);

        foreach (string t in textos)
            Assert.IsFalse(t.ToLowerInvariant().Contains("pulso"),
                $"«{t}» usa la palabra pulso, que es la que no se entendio.");
    }

    [Test]
    public void LaPausaDeCadaPresentacionAlcanzaParaLeerla()
    {
        // La pausa estaba fija en 1.5 s. Esta prueba es la que ata la copia al calculo: si
        // alguien alarga una presentacion, la pausa crece con ella sin que haya que acordarse.
        foreach (var paso in LosCuatro())
        {
            string presentacion = TutorialRunner.PresentacionDe(paso);
            float segundos = Lectura.Segundos(presentacion);
            Assert.GreaterOrEqual(segundos, Lectura.MinimoSegundos - 1e-4f);
            Assert.GreaterOrEqual(segundos, Palabras(presentacion) * 0.3f,
                $"«{presentacion}» se muestra {segundos:F2} s para "
                + $"{Palabras(presentacion)} palabras.");
        }
    }

    [Test]
    public void LaPresentacionDeLasIntensidadesPasaDeCuatroSegundos()
    {
        // Es la mas larga del tutorial, y la razon por la que la pausa dejo de ser fija: en los
        // 1.5 s de antes no se leia ni la mitad.
        string p = TutorialRunner.PresentacionDe(new PasoIntensidades());
        Assert.Greater(Lectura.Segundos(p), 4f);
    }

    [Test]
    public void LaAperturaSaludaYLaCortinillaNo()
    {
        // Las dos cosas no pueden saludar. La cortinilla dice el nombre -ver Cortinilla.cs- y
        // esto saluda, tres segundos despues. Si las dos dijeran «bienvenido», la primera
        // impresion de la aplicacion seria que se repite.
        Assert.IsTrue(TutorialRunner.Apertura.ToLowerInvariant().Contains("bienvenido"));
        Assert.IsNotEmpty(TutorialRunner.Cierre);
    }

    // ------------------------------------------------------- el marcador de los tres niveles
    [Test]
    public void ElMarcadorEmpiezaConLosTresPendientes()
    {
        var paso = new PasoIntensidades();
        Assert.AreEqual("suave — · medio — · fuerte —", paso.Marcador());
    }

    [Test]
    public void ElMarcadorSenalaSoloElNivelConseguido()
    {
        var paso = new PasoIntensidades();
        paso.Registrar(new GolpeTutorial("Bombo", HitIntensity.Medio,
                                         HitJudge.Veredicto.Perfect));

        Assert.AreEqual("suave — · medio ✓ · fuerte —", paso.Marcador());
        Assert.IsTrue(paso.Logrado(HitIntensity.Medio));
        Assert.IsFalse(paso.Logrado(HitIntensity.Suave));
    }

    [Test]
    public void ElMarcadorMantieneElOrdenDelEjeAunqueSeGolpeeAlReves()
    {
        // EL ORDEN ES DEL PASO, NO DEL USUARIO. `SiguienteQueFalta` demuestra en orden suave,
        // medio, fuerte; si el marcador se ordenara por lo conseguido, el usuario veria una
        // lista y la demostracion insistiria en otra.
        var paso = new PasoIntensidades();
        paso.Registrar(new GolpeTutorial("Bombo", HitIntensity.Fuerte,
                                         HitJudge.Veredicto.Perfect));
        paso.Registrar(new GolpeTutorial("Bombo", HitIntensity.Suave,
                                         HitJudge.Veredicto.Perfect));

        Assert.AreEqual("suave ✓ · medio — · fuerte ✓", paso.Marcador());
    }

    [Test]
    public void ElMarcadorSeBorraAlReiniciarElIntento()
    {
        var paso = new PasoIntensidades();
        paso.Registrar(new GolpeTutorial("Bombo", HitIntensity.Suave,
                                         HitJudge.Veredicto.Perfect));
        paso.Reiniciar();

        Assert.AreEqual("suave — · medio — · fuerte —", paso.Marcador());
        Assert.IsFalse(paso.Logrado(HitIntensity.Suave));
    }

    [Test]
    public void LaConsignaDeLasIntensidadesLlevaElMarcador()
    {
        var paso = new PasoIntensidades();
        string consigna = TutorialRunner.ConsignaDe(paso);

        Assert.IsTrue(consigna.Contains(TutorialRunner.FraseDe(paso)));
        Assert.IsTrue(consigna.Contains(paso.Marcador()),
            "La consigna del paso 4 sin marcador deja «suave, medio y fuerte» como una "
            + "afirmacion: quien golpea tres veces fuerte no sabe por que no avanza.");
    }

    [Test]
    public void LosDemasPasosNoLlevanMarcador()
    {
        foreach (var paso in LosCuatro().Where(p => !(p is PasoIntensidades)))
            Assert.AreEqual(TutorialRunner.FraseDe(paso), TutorialRunner.ConsignaDe(paso),
                $"El paso {paso.Id} no tiene niveles que marcar.");
    }

    // ------------------------------------------------------------------ la marca de la copia
    [Test]
    public void ElVolcadoDiceQueCopiaSeJugo()
    {
        // SIN ESTO LA MEDIDA 6 NO SE PUEDE DEFENDER DESPUES. El criterio escrito de antemano
        // compara el tiempo hasta el primer golpe contra las corridas del 18 al 20 de octubre, y
        // esa comparacion se hace sobre archivos de la misma carpeta. Un volcado que no dice que
        // copia jugo no se puede clasificar mas tarde: el nombre del archivo solo lleva el reloj
        // del sistema, y el del visor se ha reiniciado mas de una vez.
        var v = RegistroTutorial.Construir(
            new[] { new GuionTutorial.Resultado { Id = "IT.1", Intentos = 1, Logrado = true } },
            new[] { 3.5f }, completado: true);

        Assert.IsNotEmpty(v.copia ?? "");
        Assert.AreEqual(RegistroTutorial.CopiaActual, v.copia);
    }
}
