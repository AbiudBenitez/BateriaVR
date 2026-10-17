using NUnit.Framework;
using UnityEngine;

/// Elegir a qué nota se refiere un golpe es una búsqueda sobre una lista con estado, distinta
/// de juzgar qué tan bien cayó. Separarlas permite probar cada una sin montar la otra.
public class NoteMatcherTests
{
    DrumKitPiece tarola, bombo;
    NoteMatcher.Pendiente[] pendientes;

    /// Las piezas se crean en memoria: NoteMatcher solo las usa como identidad, nunca lee sus
    /// muestras, así que no hace falta cargar audio.
    [SetUp]
    public void Preparar()
    {
        tarola = ScriptableObject.CreateInstance<DrumKitPiece>();
        tarola.nombrePieza = "Tarola";
        bombo = ScriptableObject.CreateInstance<DrumKitPiece>();
        bombo.nombrePieza = "Bombo";

        // Cuatro notas: bombo en 0 y 2, tarola en 1 y 3. Tiempos en segundos.
        pendientes = new[]
        {
            new NoteMatcher.Pendiente { tiempo = 0.0, pieza = bombo,  juzgada = false },
            new NoteMatcher.Pendiente { tiempo = 0.5, pieza = tarola, juzgada = false },
            new NoteMatcher.Pendiente { tiempo = 1.0, pieza = bombo,  juzgada = false },
            new NoteMatcher.Pendiente { tiempo = 1.5, pieza = tarola, juzgada = false },
        };
    }

    [TearDown]
    public void Limpiar()
    {
        Object.DestroyImmediate(tarola);
        Object.DestroyImmediate(bombo);
    }

    [Test]
    public void EligeLaNotaDeLaPiezaGolpeada()
    {
        // Golpe de tarola cerca de 0.5 s: debe elegir el índice 1, no el 0 ni el 2.
        int i = NoteMatcher.Elegir(pendientes, 0.51, tarola, 0.060);
        Assert.AreEqual(1, i);
    }

    [Test]
    public void EligeLaMasCercanaDeEsaPieza()
    {
        // Golpe de bombo a 0.95: más cerca del índice 2 (1.0) que del 0 (0.0).
        int i = NoteMatcher.Elegir(pendientes, 0.95, bombo, 0.060);
        Assert.AreEqual(2, i);
    }

    [Test]
    public void SinCandidataEnVentanaDevuelveMenosUno()
    {
        // Golpe de tarola a 0.3: la tarola más cercana está a 0.5, o sea 200 ms. Fuera de los
        // 60 ms de ventana. No se penaliza: la batería tiene que seguir siendo tocable.
        Assert.AreEqual(-1, NoteMatcher.Elegir(pendientes, 0.3, tarola, 0.060));
    }

    [Test]
    public void NoEligeUnaNotaYaJuzgada()
    {
        pendientes[1].juzgada = true;
        Assert.AreEqual(-1, NoteMatcher.Elegir(pendientes, 0.51, tarola, 0.060));
    }

    [Test]
    public void NoCruzaPiezas()
    {
        // Hay un bombo exactamente en 1.0, pero el golpe es de tarola: no debe elegirlo.
        Assert.AreEqual(-1, NoteMatcher.Elegir(pendientes, 1.0, tarola, 0.060));
    }

    [Test]
    public void UnaListaVaciaNoRevienta()
    {
        Assert.AreEqual(-1, NoteMatcher.Elegir(new NoteMatcher.Pendiente[0], 1.0, tarola, 0.060));
    }
}
