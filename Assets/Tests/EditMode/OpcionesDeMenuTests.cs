using System;
using System.Linq;
using NUnit.Framework;

/// Qué ofrece la fila de pads en cada estado. Es una tabla: se prueba sin escena.
///
/// LO QUE ESTAS PRUEBAS PROTEGEN ES UN DEFECTO CONCRETO Y YA OCURRIDO. Los pads de la pantalla
/// de resultados seguían diciendo TUTORIAL, TOCAR y SALIR mientras sus acciones eran OTRA VEZ y
/// MENÚ: golpear el que decía SALIR llevaba al menú. El reporte fue «le di a salir y me salió el
/// de tocar». Una etiqueta que no corresponde a su acción no se ve en el editor, solo en el
/// visor, y para entonces ya costó una sesión.
public class OpcionesDeMenuTests
{
    static EstadoApp.Estado[] Todos()
        => (EstadoApp.Estado[])Enum.GetValues(typeof(EstadoApp.Estado));

    [Test]
    public void TodoEstadoDevuelveLasCincoPlazas()
    {
        // Siempre la misma longitud, aunque casi todas vengan apagadas: así quien la aplica
        // recorre un array del tamaño de la fila y no tiene que adivinar qué plaza es cuál.
        foreach (var estado in Todos())
            Assert.AreEqual(OpcionesDeMenu.Plazas, OpcionesDeMenu.De(estado).Length,
                $"El estado {estado} devuelve otra cantidad de plazas.");
    }

    [Test]
    public void ElMenuOfreceLasCincoOpciones()
    {
        var fila = OpcionesDeMenu.De(EstadoApp.Estado.Menu);
        CollectionAssert.AreEqual(
            new[] { "TUTORIAL", "INFO", "TOCAR", "LIBRE", "SALIR" },
            fila.Select(o => o.Etiqueta).ToArray(),
            "El orden es el de la geometría que construye ConstruirMenu, de izquierda a "
            + "derecha. Si los dos discrepan, cada pad hace lo del de al lado.");
    }

    [Test]
    public void CadaOpcionHaceAlgoEnElEstadoEnQueSeOFRECE()
    {
        // LA PRUEBA QUE DE VERDAD IMPORTA. Una opción que se ofrece y no lleva a ninguna parte es
        // un pad que suena, se ilumina y no hace nada: desde fuera es indistinguible de un fallo
        // de detección, y mandaría a buscar el defecto al StickTracker.
        foreach (var estado in Todos())
            foreach (var opcion in OpcionesDeMenu.De(estado))
            {
                if (!opcion.Hay) continue;

                var destino = EstadoApp.Siguiente(estado, opcion.Evento);
                Assert.AreNotEqual(estado, destino,
                    $"En {estado} se ofrece «{opcion.Etiqueta}» ({opcion.Evento}), y la tabla de "
                    + "estados no la acepta: el pad se iluminaría, sonaría y no pasaría nada.");
            }
    }

    [Test]
    public void NingunaPantallaRepiteUnaEtiquetaConOtraAccion()
    {
        // «le di a salir y me salió el de tocar». Dos etiquetas iguales con distinto efecto, o
        // dos acciones distintas bajo el mismo texto, en la misma pantalla.
        foreach (var estado in Todos())
        {
            var hay = OpcionesDeMenu.De(estado).Where(o => o.Hay).ToArray();

            Assert.AreEqual(hay.Length, hay.Select(o => o.Etiqueta).Distinct().Count(),
                $"{estado} repite una etiqueta: "
                + string.Join(", ", hay.Select(o => o.Etiqueta)));

            Assert.AreEqual(hay.Length, hay.Select(o => o.Evento).Distinct().Count(),
                $"{estado} ofrece dos veces lo mismo con dos rótulos distintos.");
        }
    }

    [Test]
    public void LaMismaPalabraSignificaLoMismoEnTodaLaAplicacion()
    {
        // MENÚ vuelve al menú en todas las pantallas donde aparece. Es la razón por la que el pad
        // de salida del modo libre se llama MENÚ y no SALIR: SALIR cierra la aplicación, y dos
        // pads con la misma palabra y distinto efecto es el defecto de arriba con otra cara.
        var porEtiqueta = Todos()
            .SelectMany(e => OpcionesDeMenu.De(e))
            .Where(o => o.Hay)
            .GroupBy(o => o.Etiqueta);

        foreach (var grupo in porEtiqueta)
            Assert.AreEqual(1, grupo.Select(o => o.Evento).Distinct().Count(),
                $"«{grupo.Key}» hace dos cosas distintas según la pantalla: "
                + string.Join(", ", grupo.Select(o => o.Evento).Distinct()));
    }

    [Test]
    public void DeTodaPantallaConFilaSeSaleAlMenuOALaAplicacion()
    {
        // La forma del encierro que de verdad ocurre: una pantalla que se abre y de la que no se
        // puede volver. El menú es el único estado del que se sale cerrando la aplicación.
        foreach (var estado in Todos())
        {
            if (!OpcionesDeMenu.UsaLaFila(estado)) continue;
            if (estado == EstadoApp.Estado.Menu) continue;

            bool vuelve = OpcionesDeMenu.De(estado)
                .Any(o => o.Hay
                       && EstadoApp.Siguiente(estado, o.Evento) == EstadoApp.Estado.Menu);

            Assert.IsTrue(vuelve, $"De {estado} no se vuelve al menu por ningun pad de la fila.");
        }
    }

    [Test]
    public void LosEstadosQueNoUsanLaFilaLaDejanApagada()
    {
        // El tutorial, la canción y el modo libre. En los tres la fila estorba: el tutorial pide
        // atención a una demostración, la canción se mide, y el modo libre tiene su propia salida
        // colgada del kit.
        foreach (var estado in new[] { EstadoApp.Estado.Bienvenida, EstadoApp.Estado.Tutorial,
                                       EstadoApp.Estado.Libre, EstadoApp.Estado.Tocando,
                                       EstadoApp.Estado.Saliendo })
            Assert.IsFalse(OpcionesDeMenu.UsaLaFila(estado),
                $"{estado} enciende la fila de pads del menu.");
    }

    [Test]
    public void LaSalidaDeInfoEstaEnElCentro()
    {
        var fila = OpcionesDeMenu.De(EstadoApp.Estado.Info);
        Assert.IsTrue(fila[2].Hay, "La unica salida de INFO tiene que caer donde ya esta la "
                                 + "mirada: la pantalla se lee de frente.");
        Assert.AreEqual("MENÚ", fila[2].Etiqueta);
        Assert.AreEqual(1, fila.Count(o => o.Hay));
    }

    [Test]
    public void LosDosDeResultadosSonVecinosDelCentroYNoLosExtremos()
    {
        // Los extremos obligan a girar para encontrar una opción que no se esperaba: la canción
        // acabó mirando al frente.
        var fila = OpcionesDeMenu.De(EstadoApp.Estado.Resultados);
        Assert.AreEqual("OTRA VEZ", fila[1].Etiqueta);
        Assert.AreEqual("MENÚ", fila[3].Etiqueta);
        Assert.IsFalse(fila[0].Hay);
        Assert.IsFalse(fila[4].Hay);
    }
}
