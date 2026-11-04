using NUnit.Framework;

/// El tiempo hasta el primer golpe de cada paso. Es la evidencia de la medida de exito 6.
///
/// CADA PRUEBA DE ABAJO ES UN DEFECTO QUE OCURRIO, medido sobre seis corridas reales en el visor:
/// el paso del pulso dio -1 en las seis, el de las intensidades en tres, y la desalineacion por
/// reintentos estaba lista para activarse en cuanto los otros dos dejaran de dar -1.
///
/// Un -1 no parece un error: se lee como «no golpeo», que es un dato plausible. Por eso tres
/// defectos convivieron en silencio en el numero del que depende el criterio escrito de antemano.
public class PrimerGolpeTests
{
    [Test]
    public void SinNadaAnotadoNoHayGolpes()
    {
        var p = new PrimerGolpe();
        Assert.AreEqual(0, p.Pasos);
        Assert.AreEqual(PrimerGolpe.NoHubo, p.De(0));
        Assert.IsEmpty(p.Valores());
    }

    [Test]
    public void SeQuedaElPrimeroDeCadaPaso()
    {
        var p = new PrimerGolpe();
        p.Anotar(0, 2.5f);
        p.Anotar(0, 0.4f);      // el segundo golpe del mismo paso no cuenta
        p.Anotar(1, 1.2f);

        Assert.AreEqual(2.5f, p.De(0), 1e-4f);
        Assert.AreEqual(1.2f, p.De(1), 1e-4f);
    }

    [Test]
    public void UnGolpeDuranteLaDemostracionNoSeCuentaNiTAPAAlSiguiente()
    {
        // DEFECTO 2, EN TRES DE SEIS CORRIDAS. El conductor encendia su bandera «ya golpeo» con
        // el primer golpe, valido o no: al impaciente que golpea mientras la baqueta fantasma
        // baja no se le media nunca el primer golpe de verdad, y el paso quedaba en -1 con tres
        // golpes registrados.
        var p = new PrimerGolpe();
        p.Anotar(0, -1f);       // golpeo mientras la baqueta demostraba
        Assert.AreEqual(PrimerGolpe.NoHubo, p.De(0), "Un golpe sin origen no es un tiempo.");

        p.Anotar(0, 1.8f);      // y despues, cuando le tocaba
        Assert.AreEqual(1.8f, p.De(0), 1e-4f,
            "El golpe de la demostracion dejo el -1 pegado y tapo el bueno.");
    }

    [Test]
    public void VariosGolpesSinOrigenNoDejanRastro()
    {
        var p = new PrimerGolpe();
        for (int i = 0; i < 34; i++) p.Anotar(2, -1f);   // los 34 golpes del paso del pulso

        // Reservo el sitio, pero no invento un tiempo que no se midio.
        Assert.AreEqual(PrimerGolpe.NoHubo, p.De(2));
    }

    [Test]
    public void LosReintentosNoDESALINEANLaLista()
    {
        // DEFECTO 3, EL QUE IBA A APARECER AL ARREGLAR LOS OTROS DOS. Se guardaba anadiendo al
        // final y la bandera se reiniciaba en cada intento, asi que un paso con tres intentos
        // dejaba TRES entradas donde habia un paso: de ahi en adelante, el tiempo de un paso
        // quedaba atribuido al siguiente. El paso del pulso llego a tres intentos en la ultima
        // corrida medida, asi que no es un caso teorico.
        var p = new PrimerGolpe();
        p.Anotar(0, 3.3f);
        p.CerrarHasta(1);

        p.Anotar(1, 1.7f);
        p.CerrarHasta(2);

        // El paso 2 con tres intentos: un golpe valido en cada uno.
        p.Anotar(2, 4.1f);
        p.Anotar(2, 2.0f);
        p.Anotar(2, 1.5f);
        p.CerrarHasta(3);

        p.Anotar(3, 0.9f);
        p.CerrarHasta(4);

        CollectionAssert.AreEqual(new[] { 3.3f, 1.7f, 4.1f, 0.9f }, p.Valores(),
            "Con reintentos la lista crecio de mas y los tiempos se corrieron de paso.");
    }

    [Test]
    public void CerrarDejaUnaEntradaPorPasoAunqueNadieGolpeara()
    {
        // Una lista mas corta que la de resultados es como se desalinean las dos, y eso ya costo
        // corregirlo una vez en la lista de segundos por paso: el tiempo del primer paso acabo
        // atribuido al segundo.
        var p = new PrimerGolpe();
        p.Anotar(0, 2.2f);
        p.CerrarHasta(3);

        Assert.AreEqual(3, p.Pasos);
        CollectionAssert.AreEqual(new[] { 2.2f, PrimerGolpe.NoHubo, PrimerGolpe.NoHubo },
                                  p.Valores());
    }

    [Test]
    public void CerrarNoBorraLoYaAnotado()
    {
        var p = new PrimerGolpe();
        p.Anotar(0, 2.2f);
        p.CerrarHasta(1);
        p.CerrarHasta(1);
        p.CerrarHasta(5);

        Assert.AreEqual(2.2f, p.De(0), 1e-4f);
    }

    [Test]
    public void CeroEsUnTiempoYNoUnaAusencia()
    {
        // Golpear en el instante exacto en que acaba la demostracion es un dato real, y distinto
        // de no golpear. Es la razon por la que la ausencia se marca con -1 y no con cero.
        var p = new PrimerGolpe();
        p.Anotar(0, 0f);

        Assert.AreEqual(0f, p.De(0), 1e-4f);
        Assert.AreNotEqual(PrimerGolpe.NoHubo, p.De(0));
    }

    [Test]
    public void UnPasoFueraDeRangoNoRevienta()
    {
        var p = new PrimerGolpe();
        p.Anotar(-1, 1f);               // no deberia pasar, pero no puede tumbar el registro
        Assert.AreEqual(0, p.Pasos);
        Assert.AreEqual(PrimerGolpe.NoHubo, p.De(7));
        Assert.AreEqual(PrimerGolpe.NoHubo, p.De(-3));
    }

    [Test]
    public void ReiniciarDejaElRegistroComoNuevo()
    {
        // La segunda vuelta al tutorial -la que se pide desde el pad TUTORIAL del menu- tiene que
        // medir desde cero. Arrastrar los tiempos de la primera es el mismo defecto que ya
        // obligo a reiniciar el guardian del volcado.
        var p = new PrimerGolpe();
        p.Anotar(0, 1f);
        p.CerrarHasta(4);
        p.Reiniciar();

        Assert.AreEqual(0, p.Pasos);
        Assert.AreEqual(PrimerGolpe.NoHubo, p.De(0));
    }
}
