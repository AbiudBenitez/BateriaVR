using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// El selector de canciones, que son DOS pantallas: que ritmo y que tan rapido.
///
/// POR QUE DOS Y NO UNA. Hay doce pistas -cuatro ritmos por tres tempos- y cinco plazas de pad.
/// Partirlo deja los dos pasos en cuatro opciones o menos, y convierte el tempo en lo que de
/// verdad es: la dificultad del mismo ejercicio. Paginar las doce habria dado dos pantallas de lo
/// mismo donde la segunda no se descubre si nadie la busca.
///
/// Se prueba sin escena porque lo que puede equivocarse son cadenas y dos tablas: que dice cada
/// pad y a que se refiere. La parte de escena -que el pad golpeado lleve su dato- la sujeta la
/// prueba de orden de la fila en EscenaCompletaTests.
public class SelectorTests
{
    readonly List<Beatmap> creados = new List<Beatmap>();
    Catalogo catalogo;

    [TearDown]
    public void Limpiar()
    {
        foreach (var b in creados) if (b != null) Object.DestroyImmediate(b);
        creados.Clear();
        if (catalogo != null) Object.DestroyImmediate(catalogo);
    }

    /// Un catalogo de juguete con los nombres que usa el importador.
    Catalogo Con(params string[] nombres)
    {
        catalogo = ScriptableObject.CreateInstance<Catalogo>();
        catalogo.pistas = nombres.Select(n =>
        {
            var b = ScriptableObject.CreateInstance<Beatmap>();
            b.name = n;
            // El BPM sale del final del nombre, igual que lo escribe gen_practica.py.
            string ultimo = n.Split('_').Last();
            b.bpm = double.TryParse(ultimo, out double v) ? v : 0.0;
            creados.Add(b);
            return b;
        }).ToArray();
        return catalogo;
    }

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
    public void UnNombreRaroNoDejaElPadSinRotulo()
    {
        // Un pad con un nombre raro se puede golpear; un pad sin rotulo no se sabe que es.
        Assert.AreEqual("PISTA", Catalogo.EtiquetaDe("pista"));
        Assert.AreEqual("07", Catalogo.EtiquetaDe("07"));
        Assert.AreEqual("", Catalogo.EtiquetaDe(""));
        Assert.AreEqual("", Catalogo.EtiquetaDe(null));
    }

    // ----------------------------------------------------------------- el ritmo, del nombre
    [Test]
    public void ElRitmoEsElTrozoDeEnMedioDelNombre()
    {
        // ES LO QUE HACE POSIBLE EL SELECTOR DE DOS PASOS SIN INVENTAR METADATOS: el nombre del
        // asset ya lleva el orden, el ritmo y el tempo.
        Assert.AreEqual("ROCK", Catalogo.RitmoDe("02_Rock_80"));
        Assert.AreEqual("ROCK", Catalogo.RitmoDe("04_Rock_120"));
        Assert.AreEqual("PULSO", Catalogo.RitmoDe("01_Pulso_80"));
        Assert.AreEqual("CONTRA TIEMPO", Catalogo.RitmoDe("05_Contra_Tiempo_90"));
    }

    [Test]
    public void UnNombreSinTempoNiOrdenNoSeQuedaSinRitmo()
    {
        // Un asset mal nombrado acaba en un grupo propio, que se ve raro en el selector.
        // Descartarlo lo dejaria fuera y nadie lo echaria en falta.
        Assert.AreEqual("PISTA", Catalogo.RitmoDe("pista"));
        Assert.AreEqual("07", Catalogo.RitmoDe("07"));
        Assert.AreEqual("", Catalogo.RitmoDe(null));
    }

    [Test]
    public void LosRitmosSalenSinRepetirYEnOrdenDeAparicion()
    {
        var c = Con("01_Pulso_80", "02_Rock_80", "03_Rock_100", "04_Rock_120");
        CollectionAssert.AreEqual(new[] { "PULSO", "ROCK" }, c.Ritmos());
    }

    [Test]
    public void LasVelocidadesDeUnRitmoVanDeMasLentaAMasRapida()
    {
        // ORDENADAS POR BPM Y NO POR NOMBRE. El numero del nombre es el mismo dato, pero el que
        // manda es el del beatmap: es el que usa el reloj, y si discreparan, el selector tiene
        // que llamar «lento» al que de verdad suena lento.
        var c = Con("04_Rock_120", "02_Rock_80", "03_Rock_100");
        var pistas = c.PistasDelRitmo("ROCK");

        CollectionAssert.AreEqual(new[] { 80.0, 100.0, 120.0 },
                                  pistas.Select(i => c.Pista(i).bpm).ToArray());
    }

    [Test]
    public void LasVelocidadesSeLlamanPorDificultadYNoPorCifra()
    {
        // Lo que el jugador elige es dificultad: «lo que varia es la velocidad en la que lo
        // juegas». El BPM exacto queda en el beatmap y en el registro, que es donde hace falta
        // para comparar sesiones.
        Assert.AreEqual("LENTO", Catalogo.EtiquetaDeVelocidad(3, 0, 80));
        Assert.AreEqual("MEDIO", Catalogo.EtiquetaDeVelocidad(3, 1, 100));
        Assert.AreEqual("RÁPIDO", Catalogo.EtiquetaDeVelocidad(3, 2, 120));

        Assert.AreEqual("LENTO", Catalogo.EtiquetaDeVelocidad(2, 0, 80));
        Assert.AreEqual("RÁPIDO", Catalogo.EtiquetaDeVelocidad(2, 1, 120));

        // Con un numero de velocidades que nadie ha pedido, se cae a la cifra en vez de inventar
        // una escala de cinco palabras.
        Assert.AreEqual("90 BPM", Catalogo.EtiquetaDeVelocidad(5, 2, 90));
    }

    // ----------------------------------------------------------------- pantalla 1: el ritmo
    [Test]
    public void LaPrimeraPantallaPideRITMOYNoCancion()
    {
        // De aqui no se sale tocando, se sale a elegir velocidad. Es la razon por la que
        // PedirRitmo es un evento aparte: si fuera PedirCancion con otro numero, habria que
        // mirar en que estado estamos para saber que significa ese numero.
        var fila = OpcionesDeMenu.DeSeleccion(new[] { "PULSO", "ROCK", "CONTRA" });

        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(EstadoApp.Evento.PedirRitmo, fila[i].Evento);
            Assert.AreEqual(i, fila[i].Dato, "El dato de esta pantalla es el indice del RITMO.");
        }
    }

    // ----------------------------------------------------------------- pantalla 2: la velocidad
    [Test]
    public void LaSegundaPantallaLLEVAElIndiceDeLaPistaYNoLaPosicion()
    {
        // LA PRUEBA QUE DE VERDAD IMPORTA DE ESTA PANTALLA. Su fila son las velocidades DE UN
        // RITMO, asi que su tercera plaza puede ser la novena pista del catalogo. Si el dato
        // fuera la posicion en la fila, quien recibe el golpe tendria que recordar que ritmo se
        // eligio para traducirla: un estado de mas que se desincroniza, y el sintoma seria
        // "elegi rapido y me puso otra cancion".
        var fila = OpcionesDeMenu.DeVelocidad(new[] { "LENTO", "MEDIO", "RÁPIDO" },
                                              new[] { 7, 8, 9 });

        Assert.AreEqual(EstadoApp.Evento.PedirCancion, fila[0].Evento);
        Assert.AreEqual(7, fila[0].Dato);
        Assert.AreEqual(8, fila[1].Dato);
        Assert.AreEqual(9, fila[2].Dato);
    }

    [Test]
    public void SinDatosLaFilaCaeEnLaPosicion()
    {
        // La primera pantalla no pasa datos porque ahi la posicion ES el indice del ritmo.
        var fila = OpcionesDeMenu.DeSeleccion(new[] { "A", "B" });
        Assert.AreEqual(0, fila[0].Dato);
        Assert.AreEqual(1, fila[1].Dato);
    }

    // ----------------------------------------------------------------- lo comun a las dos
    [Test]
    public void LaSalidaVaEnElExtremoDerecho()
    {
        foreach (var fila in new[] { OpcionesDeMenu.DeSeleccion(new[] { "A", "B", "C", "D" }),
                                     OpcionesDeMenu.DeVelocidad(new[] { "A", "B", "C", "D" },
                                                                new[] { 0, 1, 2, 3 }) })
        {
            Assert.AreEqual("MENÚ", fila[OpcionesDeMenu.Plazas - 1].Etiqueta);
            Assert.AreEqual(EstadoApp.Evento.PedirMenu, fila[OpcionesDeMenu.Plazas - 1].Evento);
            Assert.AreEqual(OpcionesDeMenu.Plazas, fila.Count(o => o.Hay));
        }
    }

    [Test]
    public void SiempreHaySALIDAAunqueNoHayaNada()
    {
        // La forma del encierro que de verdad ocurre: una pantalla que se abre y de la que no se
        // puede volver. Un catalogo vacio no puede producirla.
        foreach (var fila in new[] { OpcionesDeMenu.DeSeleccion(null),
                                     OpcionesDeMenu.DeSeleccion(new string[0]),
                                     OpcionesDeMenu.DeVelocidad(null, null) })
        {
            Assert.IsTrue(fila.Any(o => o.Hay && o.Evento == EstadoApp.Evento.PedirMenu));
            Assert.AreEqual(1, fila.Count(o => o.Hay));
        }
    }

    [Test]
    public void LasOpcionesQueNoCabenNoDESPLAZANLaSalida()
    {
        // Con seis opciones no caben las seis. Lo que no puede pasar es que la de mas empuje al
        // MENU fuera de la fila: entonces la pantalla se abriria sin salida.
        var fila = OpcionesDeMenu.DeSeleccion(new[] { "A", "B", "C", "D", "E", "F" });

        Assert.AreEqual("MENÚ", fila[OpcionesDeMenu.Plazas - 1].Etiqueta);
        Assert.AreEqual(OpcionesDeMenu.OpcionesQueCaben,
            fila.Count(o => o.Hay && o.Evento == EstadoApp.Evento.PedirRitmo));
    }

    [Test]
    public void DoceePistasEnCuatroRitmosCabenEnLasDosPantallas()
    {
        // EL CASO QUE MOTIVO LAS DOS PANTALLAS. Doce pistas no caben en cinco plazas; cuatro
        // ritmos y tres velocidades, si, con sitio de sobra para el MENU en las dos.
        var c = Con("01_Pulso_80", "01_Pulso_100", "01_Pulso_120",
                    "02_Rock_80", "02_Rock_100", "02_Rock_120",
                    "03_Contra_80", "03_Contra_100", "03_Contra_120",
                    "04_Acentos_80", "04_Acentos_100", "04_Acentos_120");

        var ritmos = c.Ritmos();
        Assert.AreEqual(4, ritmos.Length);
        Assert.LessOrEqual(ritmos.Length, OpcionesDeMenu.OpcionesQueCaben);

        foreach (var ritmo in ritmos)
        {
            var pistas = c.PistasDelRitmo(ritmo);
            Assert.AreEqual(3, pistas.Length, ritmo);
            Assert.LessOrEqual(pistas.Length, OpcionesDeMenu.OpcionesQueCaben, ritmo);
        }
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
            Assert.IsEmpty(c.Ritmos());
            Assert.IsEmpty(c.PistasDelRitmo("ROCK"));
        }
        finally { Object.DestroyImmediate(c); }
    }
}
