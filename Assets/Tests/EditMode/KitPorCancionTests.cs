using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// El kit armado para cada cancion: que piezas quedan y donde.
///
/// SE MONTA UN KIT DE JUGUETE EN MEMORIA. No hace falta escena: lo que se comprueba es que los
/// pads que la pista no pide quedan apagados, que los que quedan van a donde dice DisposicionKit
/// y que volver al kit completo los devuelve a su sitio. Los angulos ya los prueba
/// DisposicionKitTests; esto prueba que se APLICAN.
public class KitPorCancionTests
{
    GameObject raiz;
    readonly List<DrumKitPiece> piezas = new List<DrumKitPiece>();

    [TearDown]
    public void Limpiar()
    {
        if (raiz != null) Object.DestroyImmediate(raiz);
        foreach (var p in piezas) if (p != null) Object.DestroyImmediate(p);
        piezas.Clear();
    }

    /// Un kit con los siete pads, como el que monta ConstruirKit.
    KitPorCancion Montar()
    {
        raiz = new GameObject("Kit");
        var porCancion = raiz.AddComponent<KitPorCancion>();

        var pads = new List<DrumPad>();
        foreach (string nombre in DisposicionKit.Orden)
        {
            var go = new GameObject($"Pad_{nombre}");
            go.transform.SetParent(raiz.transform, false);

            var pieza = ScriptableObject.CreateInstance<DrumKitPiece>();
            pieza.nombrePieza = nombre;
            piezas.Add(pieza);

            var pad = go.AddComponent<DrumPad>();
            var sp = new SerializedObject(pad);
            sp.FindProperty("pieza").objectReferenceValue = pieza;
            sp.ApplyModifiedProperties();

            pads.Add(pad);
        }

        var so = new SerializedObject(porCancion);
        var arr = so.FindProperty("pads");
        arr.arraySize = pads.Count;
        for (int i = 0; i < pads.Count; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = pads[i];
        so.ApplyModifiedProperties();

        return porCancion;
    }

    DrumPad Pad(string pieza)
        => raiz.GetComponentsInChildren<DrumPad>(true).First(p => p.NombrePieza == pieza);

    [Test]
    public void SoloQuedanLasPiezasQueLaPistaPide()
    {
        // EL CASO REAL, NO UN EJEMPLO: las cuatro pistas de practica piden bombo y tarola.
        var kit = Montar();
        kit.Aplicar(new[] { "Bombo", "Tarola" });

        Assert.IsTrue(Pad("Bombo").gameObject.activeSelf);
        Assert.IsTrue(Pad("Tarola").gameObject.activeSelf);

        foreach (string otra in new[] { "Crash", "HiHat", "TomAlto", "Platillo", "TomBajo" })
            Assert.IsFalse(Pad(otra).gameObject.activeSelf,
                $"{otra} sigue encendido y ninguna pista lo pide.");
    }

    [Test]
    public void LasQueQuedanSeRECOLOCANDondeDiceLaTabla()
    {
        var kit = Montar();
        kit.Aplicar(new[] { "Bombo", "Tarola" });

        // Con dos piezas, la fila compacta: misma altura y mismo radio, a mas menos medio paso.
        var puestos = DisposicionKit.Para(new[] { "Bombo", "Tarola" });
        foreach (var puesto in puestos)
        {
            Vector3 esperada = DisposicionKit.Centro(puesto);
            Vector3 real = Pad(puesto.Pieza).transform.localPosition;
            Assert.AreEqual(esperada.x, real.x, 1e-3f, puesto.Pieza);
            Assert.AreEqual(esperada.y, real.y, 1e-3f, puesto.Pieza);
            Assert.AreEqual(esperada.z, real.z, 1e-3f, puesto.Pieza);
        }
    }

    [Test]
    public void ConDosPiezasElKitPierdeTodoElRecorridoVertical()
    {
        // ES LO QUE SE GANA, y no es espacio: es campo de vision. Con la mirada en la tarola, el
        // crash quedaba 37 grados por encima y en la practica no se veia.
        var kit = Montar();
        kit.Aplicar(new[] { "Bombo", "Tarola" });

        var alturas = new[] { Pad("Bombo"), Pad("Tarola") }
            .Select(p => p.transform.localPosition.y).ToArray();

        Assert.AreEqual(alturas[0], alturas[1], 1e-3f,
            "Con dos piezas las dos van a la misma altura: cero recorrido vertical.");
    }

    [Test]
    public void VolverAlKitCompletoEnciendeLasSieteYLasDevuelveASuSitio()
    {
        // LO NECESITAN EL TUTORIAL Y EL MODO LIBRE. El paso 2 del tutorial pide recorrer el kit
        // entero: con el kit de la cancion anterior, ese paso no se completaria nunca.
        var kit = Montar();
        kit.Aplicar(new[] { "Bombo", "Tarola" });
        kit.Completo();

        var completa = DisposicionKit.Completa();
        foreach (var puesto in completa)
        {
            var pad = Pad(puesto.Pieza);
            Assert.IsTrue(pad.gameObject.activeSelf, puesto.Pieza);

            Vector3 esperada = DisposicionKit.Centro(puesto);
            Assert.AreEqual(esperada.y, pad.transform.localPosition.y, 1e-3f, puesto.Pieza);
            Assert.AreEqual(esperada.x, pad.transform.localPosition.x, 1e-3f, puesto.Pieza);
        }
    }

    [Test]
    public void UnaPistaSinPiezasDejaElKitCOMPLETOYNoVacio()
    {
        // Una lista vacia es un beatmap sin notas o un error de lectura. Apagar las siete piezas
        // dejaria al jugador delante de un claro sin bateria preguntandose que rompio.
        var kit = Montar();
        kit.Aplicar(new string[0]);

        foreach (string pieza in DisposicionKit.Orden)
            Assert.IsTrue(Pad(pieza).gameObject.activeSelf, $"{pieza} quedo apagado.");
    }

    [Test]
    public void NingunParDePadsSeSolapaDespuesDeRecolocar()
    {
        // La misma comprobacion que KitLayoutTests hace sobre la escena, pero sobre el kit que
        // esta clase deja: recolocar mal es la unica forma nueva de producir el defecto que ya
        // costo cinco pares solapados -tarola y bombo a 8 cm, un golpe disparando dos piezas.
        var kit = Montar();

        for (int n = 1; n <= DisposicionKit.Orden.Length; n++)
        {
            kit.Aplicar(DisposicionKit.Orden.Take(n).ToArray());

            var activos = raiz.GetComponentsInChildren<DrumPad>(false);
            Assert.AreEqual(n, activos.Length, $"Con {n} piezas quedaron {activos.Length} pads.");

            for (int i = 0; i < activos.Length; i++)
                for (int j = i + 1; j < activos.Length; j++)
                {
                    float d = Vector3.Distance(activos[i].transform.localPosition,
                                               activos[j].transform.localPosition);
                    Assert.GreaterOrEqual(d, DisposicionKit.SeparacionMinima - 1e-4f,
                        $"Con {n} piezas, {activos[i].NombrePieza} y {activos[j].NombrePieza} "
                        + $"quedaron a {d:F3} m.");
                }
        }
    }

    [Test]
    public void UnaPiezaDesconocidaSeQuejaConSuNombre()
    {
        // Un beatmap que nombra una pieza que no existe es un defecto. Descartarla en silencio
        // dejaria una nota sin pad al que viajar, y el sintoma seria "el bombo no me marca".
        var kit = Montar();
        var e = Assert.Throws<System.ArgumentException>(
            () => kit.Aplicar(new[] { "Tarola", "Cencerro" }));

        Assert.IsTrue(e.Message.Contains("Cencerro"), e.Message);
    }

    // ------------------------------------------------------- las piezas del tutorial
    [Test]
    public void ElKitDelTutorialCabeEnUnaFilaSinRecorridoVertical()
    {
        // ES LA RAZON DE SER DE ESA LISTA. Con mas de cuatro piezas vuelve la disposicion de
        // siete, con 18.4 grados de elevacion, y el tutorial volveria a obligar a buscar pads
        // girando la cabeza: justo lo que se reporto.
        Assert.LessOrEqual(TutorialRunner.PiezasDelTutorial.Length,
                           DisposicionKit.MaximoEnUnaFila,
            "Con mas piezas que las que caben en una fila, el tutorial recupera el recorrido "
            + "vertical que esta lista existe para quitar.");

        var puestos = DisposicionKit.Para(TutorialRunner.PiezasDelTutorial);
        foreach (var p in puestos)
        {
            Assert.AreEqual(DisposicionKit.AlturaEnUnaFila, p.Altura, 1e-3f, p.Pieza);
            Assert.AreEqual(DisposicionKit.RadioEnUnaFila, p.Radio, 1e-3f, p.Pieza);
        }
    }

    [Test]
    public void ElKitDelTutorialLLEVAElPadDeEnsayo()
    {
        // El bombo es el pad sobre el que se demuestran el pulso y las intensidades -los pasos 3
        // y 4-. Sin el en la lista, esos dos pasos se demostrarian sobre una pieza APAGADA: la
        // baqueta fantasma bajaria a un sitio donde no hay nada y el paso no se completaria.
        CollectionAssert.Contains(TutorialRunner.PiezasDelTutorial, "Bombo",
            "El pad de ensayo tiene que estar encendido durante el tutorial.");

        // Y la tarola, que es la otra pieza que piden todas las pistas de practica: el tutorial
        // no deberia dejar sin presentar una pieza que la primera cancion va a exigir.
        CollectionAssert.Contains(TutorialRunner.PiezasDelTutorial, "Tarola");
    }

    [Test]
    public void TodasLasPiezasDelTutorialSonDelKit()
    {
        // Un nombre mal escrito aqui no se ve: DisposicionKit se queja, pero solo al arrancar el
        // tutorial en el visor, y el sintoma seria "el tutorial no arranca".
        Assert.DoesNotThrow(
            () => DisposicionKit.EnOrdenDelKit(TutorialRunner.PiezasDelTutorial));

        Assert.AreEqual(TutorialRunner.PiezasDelTutorial.Length,
                        TutorialRunner.PiezasDelTutorial.Distinct().Count(),
                        "Una pieza repetida dejaria el paso de recorrer el kit con menos "
                        + "objetivos de los que la lista aparenta.");
    }

    [Test]
    public void ElTutorialDejaElKitDeCuatroYElModoLibreLoDevuelveCompleto()
    {
        // Las dos transiciones que de verdad ocurren: TUTORIAL desde el menu y luego LIBRE.
        var kit = Montar();

        kit.Aplicar(TutorialRunner.PiezasDelTutorial);
        Assert.AreEqual(4, kit.Activas.Count);
        Assert.IsFalse(Pad("Crash").gameObject.activeSelf);

        kit.Completo();
        Assert.AreEqual(7, kit.Activas.Count);
        Assert.IsTrue(Pad("Crash").gameObject.activeSelf);
    }

    [Test]
    public void DiceQuePiezasDejoActivas()
    {
        var kit = Montar();
        kit.Aplicar(new[] { "Bombo", "Tarola" });

        CollectionAssert.AreEquivalent(new[] { "Tarola", "Bombo" }, kit.Activas);
    }
}
