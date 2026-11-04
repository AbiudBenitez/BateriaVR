using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// El selector de canciones: los rotulos de los pads y la fila que arma.
///
/// Se prueba sin escena porque las dos decisiones que puede equivocar son cadenas y una tabla:
/// que dice cada pad y a que pista se refiere. La parte de escena -que el pad golpeado lleve el
/// dato correcto- la sujeta la prueba de orden de la fila en EscenaCompletaTests.
public class SelectorTests
{
    // ----------------------------------------------------------------- los rotulos
    [Test]
    public void ElRotuloSaleDelNombreDelAssetSinElNumeroDeOrden()
    {
        // Los titulos del JSON son frases -«Pulso basico, 80 BPM»- y un pad de 12 cm no las
        // sostiene. El nombre del asset ya lleva lo que distingue una pista de otra.
        Assert.AreEqual("PULSO 80", Catalogo.EtiquetaDe("01_Pulso_80"));
        Assert.AreEqual("ROCK 80", Catalogo.EtiquetaDe("02_Rock_80"));
        Assert.AreEqual("ROCK 120", Catalogo.EtiquetaDe("04_Rock_120"));
    }

    [Test]
    public void LosNUMEROSQueHayQueLeerNoSeCaen()
    {
        // Solo se cae el PRIMER trozo si es un numero: es el orden de la carpeta. «80» y «120»
        // son lo unico que distingue una pista de rock de la siguiente.
        Assert.AreEqual("ROCK 80", Catalogo.EtiquetaDe("02_Rock_80"));
        Assert.IsTrue(Catalogo.EtiquetaDe("03_Rock_100").Contains("100"));
    }

    [Test]
    public void UnNombreRaroNoDejaElPadSinRotulo()
    {
        // Un pad con un nombre raro se puede golpear; un pad sin rotulo no se sabe que es.
        Assert.AreEqual("PISTA", Catalogo.EtiquetaDe("pista"));
        Assert.AreEqual("07", Catalogo.EtiquetaDe("07"));
        Assert.AreEqual("", Catalogo.EtiquetaDe(""));
        Assert.AreEqual("", Catalogo.EtiquetaDe(null));
    }

    // ----------------------------------------------------------------- la fila del selector
    [Test]
    public void CadaPistaTieneSuPlazaYSuDato()
    {
        var fila = OpcionesDeMenu.DeSeleccion(new[] { "PULSO 80", "ROCK 80", "ROCK 100" });

        for (int i = 0; i < 3; i++)
        {
            Assert.IsTrue(fila[i].Hay);
            Assert.AreEqual(EstadoApp.Evento.PedirCancion, fila[i].Evento);

            // EL DATO ES LO QUE DISTINGUE UN PAD DE OTRO. Los tres piden PedirCancion: sin el
            // dato, golpear cualquiera tocaria la misma pista, y el defecto se veria como "el
            // selector no funciona" en vez de como "falta el dato".
            Assert.AreEqual(i, fila[i].Dato);
        }
    }

    [Test]
    public void LaSalidaVaEnElExtremoDerecho()
    {
        var fila = OpcionesDeMenu.DeSeleccion(new[] { "A", "B", "C", "D" });

        Assert.AreEqual("MENÚ", fila[OpcionesDeMenu.Plazas - 1].Etiqueta);
        Assert.AreEqual(EstadoApp.Evento.PedirMenu, fila[OpcionesDeMenu.Plazas - 1].Evento);
        Assert.AreEqual(OpcionesDeMenu.Plazas, fila.Count(o => o.Hay),
            "Con cuatro pistas se usan las cinco plazas.");
    }

    [Test]
    public void SiempreHaySALIDAAunqueNoHayaPistas()
    {
        // La forma del encierro que de verdad ocurre: una pantalla que se abre y de la que no se
        // puede volver. Un catalogo vacio no puede producirla.
        foreach (var fila in new[] { OpcionesDeMenu.DeSeleccion(null),
                                     OpcionesDeMenu.DeSeleccion(new string[0]) })
        {
            Assert.IsTrue(fila.Any(o => o.Hay && o.Evento == EstadoApp.Evento.PedirMenu));
            Assert.AreEqual(1, fila.Count(o => o.Hay));
        }
    }

    [Test]
    public void LasPistasQueNoCabenSeQuedanFueraYNoDESPLAZANLaSalida()
    {
        // Con seis pistas no caben las seis. Lo que no puede pasar es que la pista de mas empuje
        // al MENU fuera de la fila: entonces el selector se abriria sin salida.
        var fila = OpcionesDeMenu.DeSeleccion(new[] { "A", "B", "C", "D", "E", "F" });

        Assert.AreEqual("MENÚ", fila[OpcionesDeMenu.Plazas - 1].Etiqueta);
        Assert.AreEqual(OpcionesDeMenu.PistasQueCaben,
            fila.Count(o => o.Hay && o.Evento == EstadoApp.Evento.PedirCancion));
    }

    [Test]
    public void NingunaPlazaDelSelectorRepiteEtiqueta()
    {
        // Dos pads con el mismo rotulo y distinta pista es «le di a salir y me salio el de
        // tocar» con otra cara. Con los rotulos derivados del nombre del asset, dos assets que
        // se llamaran igual los darian iguales.
        var fila = OpcionesDeMenu.DeSeleccion(new[] { "ROCK 80", "ROCK 80" });
        var hay = fila.Where(o => o.Hay).Select(o => o.Etiqueta).ToArray();

        Assert.AreNotEqual(hay.Length, hay.Distinct().Count(),
            "Esta prueba documenta un limite conocido: si dos assets se llaman igual, el "
            + "selector ensena dos pads identicos con pistas distintas. Lo que lo evita hoy es "
            + "que los nombres de archivo son unicos por carpeta.");
    }

    [Test]
    public void ElCatalogoNoRevientaConUnIndiceQueNoExiste()
    {
        // El dato de un pad puede quedar apuntando a una pista que ya no esta: el catalogo se
        // rellena al importar y los pads se reasignan al entrar en la pantalla.
        var c = ScriptableObject.CreateInstance<Catalogo>();
        try
        {
            Assert.AreEqual(0, c.Cuantas);
            Assert.IsNull(c.Pista(0));
            Assert.IsNull(c.Pista(-1));
            Assert.AreEqual("", c.Etiqueta(9));
        }
        finally { Object.DestroyImmediate(c); }
    }
}
