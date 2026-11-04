using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// Las disposiciones del kit. Geometria sobre una tabla: no abre escena.
///
/// KitLayoutTests ya comprueba que los pads de la ESCENA no se solapen. Estas pruebas cubren lo
/// que esa no puede ver: las disposiciones que solo existen en memoria, cuando la canción pide
/// dos o tres piezas y el kit se recoloca en el visor.
public class DisposicionKitTests
{
    // La tabla de las siete, tal como estaba en ConstruirKit. Esta copia es DELIBERADA: es la
    // prueba dorada de la mudanza. Si alguien cambia un angulo en DisposicionKit sin cambiarlo
    // aqui, se entera; y al moverla de sitio, estas cifras son la constancia de que llego igual.
    static readonly (string pieza, float grados, float radio, float altura)[] Esperada =
    {
        ("Crash",    -79f, 0.60f, 1.02f),
        ("HiHat",    -47f, 0.60f, 1.06f),
        ("TomAlto",  -39f, 0.50f, 0.76f),
        ("Tarola",     0f, 0.50f, 0.76f),
        ("Bombo",     39f, 0.50f, 0.76f),
        ("Platillo",  47f, 0.60f, 1.06f),
        ("TomBajo",   79f, 0.60f, 0.76f),
    };

    [Test]
    public void LaDisposicionCompletaEsLaTablaMedida()
    {
        var c = DisposicionKit.Completa();
        Assert.AreEqual(Esperada.Length, c.Length, "El kit son siete piezas.");
        for (int i = 0; i < c.Length; i++)
        {
            Assert.AreEqual(Esperada[i].pieza, c[i].Pieza, $"Pieza {i}.");
            Assert.AreEqual(Esperada[i].grados, c[i].Grados, 1e-3f, $"Angulo de {c[i].Pieza}.");
            Assert.AreEqual(Esperada[i].radio, c[i].Radio, 1e-3f, $"Radio de {c[i].Pieza}.");
            Assert.AreEqual(Esperada[i].altura, c[i].Altura, 1e-3f, $"Altura de {c[i].Pieza}.");
        }
    }

    [Test]
    public void ElOrdenCubreLasSietePiezasSinRepetir()
    {
        Assert.AreEqual(7, DisposicionKit.Orden.Length);
        Assert.AreEqual(7, DisposicionKit.Orden.Distinct().Count());
        CollectionAssert.AreEqual(DisposicionKit.Orden,
            DisposicionKit.Completa().Select(p => p.Pieza).ToArray(),
            "Completa tiene que ir en el mismo orden que Orden, o un subconjunto saldria "
            + "ordenado de una forma y pintado de otra.");
    }

    [Test]
    public void NingunParDePadsSeSolapaEnNingunaDisposicion()
    {
        // LA PRUEBA QUE JUSTIFICA LA CLASE. Es el defecto que ya ocurrio una vez en la escena
        // -Tarola y Bombo a 8 cm, un golpe disparando dos piezas- pero aqui aplicado a las
        // disposiciones que se calculan en el visor y que ninguna prueba de escena puede ver.
        for (int n = 1; n <= DisposicionKit.Orden.Length; n++)
        {
            var piezas = DisposicionKit.Orden.Take(n).ToArray();
            var d = DisposicionKit.Para(piezas);
            Assert.AreEqual(n, d.Length, $"Con {n} piezas pedidas salieron {d.Length} puestos.");

            for (int i = 0; i < d.Length; i++)
                for (int j = i + 1; j < d.Length; j++)
                {
                    float dist = Vector3.Distance(DisposicionKit.Centro(d[i]),
                                                  DisposicionKit.Centro(d[j]));
                    Assert.GreaterOrEqual(dist, DisposicionKit.SeparacionMinima - 1e-4f,
                        $"Con {n} piezas, '{d[i]}' y '{d[j]}' quedan a {dist:F3} m y necesitan "
                        + $"{DisposicionKit.SeparacionMinima:F3} m. Un golpe entre los dos "
                        + "dispararia AMBOS: sonarian dos piezas de un solo golpe.");
                }
        }
    }

    [Test]
    public void HastaCuatroPiezasElKitVaATodaUnaAlturaYUnRadio()
    {
        // CERO RECORRIDO VERTICAL es el punto de la fila compacta: el kit entero dentro del
        // campo de vision, sin levantar la cabeza con el visor puesto.
        for (int n = 1; n <= DisposicionKit.MaximoEnUnaFila; n++)
        {
            var d = DisposicionKit.Para(DisposicionKit.Orden.Take(n));
            Assert.AreEqual(1, d.Select(p => p.Altura).Distinct().Count(),
                $"Con {n} piezas hay mas de una altura: "
                + string.Join(", ", d.Select(p => p.ToString())));
            Assert.AreEqual(1, d.Select(p => p.Radio).Distinct().Count(),
                $"Con {n} piezas hay mas de un radio.");
            Assert.AreEqual(DisposicionKit.AlturaEnUnaFila, d[0].Altura, 1e-3f);
            Assert.AreEqual(DisposicionKit.RadioEnUnaFila, d[0].Radio, 1e-3f);
        }
    }

    [Test]
    public void LaFilaCompactaEstaCentradaEnElFrente()
    {
        // Si no esta centrada, el kit de dos piezas aparece escorado a un lado y el jugador
        // tiene que girarse para algo que cabe de frente.
        var dos = DisposicionKit.Para(new[] { "Tarola", "Bombo" });
        Assert.AreEqual(0f, dos.Sum(p => p.Grados), 1e-3f, "Los angulos no estan centrados.");
        Assert.AreEqual(-DisposicionKit.PasoEnUnaFila / 2f, dos[0].Grados, 1e-3f);
        Assert.AreEqual(DisposicionKit.PasoEnUnaFila / 2f, dos[1].Grados, 1e-3f);

        var tres = DisposicionKit.Para(new[] { "HiHat", "Tarola", "Bombo" });
        Assert.AreEqual(0f, tres[1].Grados, 1e-3f, "Con tres piezas, la de en medio va al frente.");
    }

    [Test]
    public void ElArcoSeEstrechaAlQuitarPiezas()
    {
        float arco(int n) => DisposicionKit.Para(DisposicionKit.Orden.Take(n))
                                          .Max(p => Mathf.Abs(p.Grados));

        Assert.Less(arco(2), arco(3), "Dos piezas tienen que caber mas al frente que tres.");
        Assert.Less(arco(3), arco(4));
        Assert.Less(arco(4), arco(7),
            "Si cuatro piezas abarcan lo mismo que siete, la fila compacta no sirve de nada.");
        Assert.Less(arco(4), 60f, "Cuatro piezas en una fila dan mas menos 57 grados.");
    }

    [Test]
    public void DeCincoEnAdelanteSeConservaLaDisposicionDeSiete()
    {
        // No se finge una mejora que no existe: con cinco en una fila el arco llega a mas menos
        // 76 grados y vuelve el problema de los extremos de lado.
        var completa = DisposicionKit.Completa().ToDictionary(p => p.Pieza);
        foreach (int n in new[] { 5, 6, 7 })
            foreach (var p in DisposicionKit.Para(DisposicionKit.Orden.Take(n)))
            {
                var original = completa[p.Pieza];
                Assert.AreEqual(original.Grados, p.Grados, 1e-3f, $"Angulo de {p.Pieza} con {n}.");
                Assert.AreEqual(original.Radio, p.Radio, 1e-3f, $"Radio de {p.Pieza} con {n}.");
                Assert.AreEqual(original.Altura, p.Altura, 1e-3f, $"Altura de {p.Pieza} con {n}.");
            }
    }

    [Test]
    public void ElOrdenIzquierdaDerechaEsElMismoEnTodasLasDisposiciones()
    {
        // Entra desordenado a proposito: lo que manda es Orden, no como lo pidio la cancion.
        var d = DisposicionKit.Para(new[] { "Bombo", "Crash", "Tarola" });
        CollectionAssert.AreEqual(new[] { "Crash", "Tarola", "Bombo" },
            d.Select(p => p.Pieza).ToArray());

        for (int n = 1; n <= DisposicionKit.Orden.Length; n++)
        {
            var puestos = DisposicionKit.Para(DisposicionKit.Orden.Take(n));
            for (int i = 1; i < puestos.Length; i++)
                Assert.Less(puestos[i - 1].Grados, puestos[i].Grados,
                    $"Con {n} piezas, '{puestos[i - 1].Pieza}' no queda a la izquierda de "
                    + $"'{puestos[i].Pieza}'.");
        }
    }

    [Test]
    public void UnaPiezaRepetidaSeCuentaUnaVez()
    {
        var d = DisposicionKit.Para(new[] { "Tarola", "Bombo", "Tarola" });
        Assert.AreEqual(2, d.Length);
    }

    [Test]
    public void UnaPiezaDesconocidaSeQuejaConSuNombre()
    {
        // Descartarla en silencio dejaria una nota del beatmap sin pad al que viajar, y el
        // sintoma -"una nota no llega"- no se pareceria a la causa.
        var e = Assert.Throws<System.ArgumentException>(
            () => DisposicionKit.Para(new[] { "Tarola", "Cencerro" }));
        Assert.That(e.Message, Does.Contain("Cencerro"),
            "El mensaje tiene que decir QUE pieza no conoce.");
    }

    [Test]
    public void ElCentroSeCalculaDesdeElOrigenEnCero()
    {
        // Misma cuenta que hacia ConstruirKit: (sen·radio, altura, cos·radio).
        var frente = new DisposicionKit.Puesto
            { Pieza = "Tarola", Grados = 0f, Radio = 0.5f, Altura = 0.76f };
        var c = DisposicionKit.Centro(frente);
        Assert.AreEqual(0f, c.x, 1e-4f);
        Assert.AreEqual(0.76f, c.y, 1e-4f);
        Assert.AreEqual(0.5f, c.z, 1e-4f, "A cero grados, el pad va justo al frente.");

        var derecha = new DisposicionKit.Puesto
            { Pieza = "X", Grados = 90f, Radio = 0.5f, Altura = 1f };
        var d = DisposicionKit.Centro(derecha);
        Assert.AreEqual(0.5f, d.x, 1e-4f, "Un angulo positivo va a la DERECHA.");
        Assert.AreEqual(0f, d.z, 1e-4f);
    }

    [Test]
    public void SinPiezasNoSeRompe()
    {
        Assert.AreEqual(0, DisposicionKit.Para(new string[0]).Length);
        Assert.AreEqual(0, DisposicionKit.EnOrdenDelKit(new string[0]).Length);
    }
}
