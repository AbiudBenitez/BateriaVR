using NUnit.Framework;

/// Las cuentas del tamaño de un texto en el mundo.
///
/// CADA PRUEBA DE AQUÍ ES UN PASO DEL DEFECTO QUE SE REPORTÓ TRES VECES. La pantalla de
/// información salió «de lado», luego «volteada» y luego «muy a la izquierda, no al centro y muy
/// pequeña». Las dos primeras eran de sitio y las arregló `Mirador`. La tercera era de TAMAÑO: el
/// cuerpo de la letra y el ancho del rect se habían elegido por separado, y el rect estaba
/// calculado para un cuerpo catorce veces mayor que el que acabó puesto.
///
/// Por eso centrar el texto no arregló nada: lo que estaba descentrado no era el texto dentro del
/// bloque, era el bloque dentro de un rect cuatro veces más ancho que él.
public class MedidaDeTextoTests
{
    // El Indicador de pad golpeado: el único cuerpo que se validó en el visor como cómodo de
    // leer. Está en la escena, en 0.200, a un metro sesenta y cuatro de los ojos.
    const float CuerpoDelIndicador = 0.20f;
    const float DistanciaDelIndicador = 1.64f;

    // La pantalla de información, con los valores nuevos.
    const float CuerpoDelPanel = 0.26f;
    const int CaracteresDelPanel = 60;
    // Ya no es 1.2: la distancia la calcula `Mirador.DistanciaQueDespeja` a partir del alto del
    // bloque, para que el pie del texto no caiga donde esta la fila de pads del menu.
    const float DistanciaDelPanel = 1.56f;

    [Test]
    public void ElCuerpoRenderizadoEsElFactorDeTMPEnTresDimensiones()
    {
        // 0.1 m por unidad de fontSize. Es la cuenta de la que cuelga todo lo demás, y la que
        // nadie había escrito en ningún sitio: estaba repartida entre un comentario de
        // JudgePopup, el valor del Indicador en la escena y un número a mano en este panel.
        Assert.AreEqual(0.020f, MedidaDeTexto.Em(CuerpoDelIndicador), 1e-6f,
            "El Indicador está en 0.200 y se ve como letras de 2 cm.");
        Assert.AreEqual(0.026f, MedidaDeTexto.Em(CuerpoDelPanel), 1e-6f);
    }

    [Test]
    public void ELDEFECTOUnRectDeMetroVeinteConCuerpoDeDiezCabeDoscientosCuarentaCaracteres()
    {
        // LA CAUSA, EN UN NÚMERO. El rect decía 1.2 m de ancho con el comentario «salen unos 60
        // caracteres por línea». Con el cuerpo que había puesto caben 240, así que la línea más
        // larga de la atribución -182 caracteres- no llegaba nunca al borde: TMP no ajustaba
        // nada y el bloque se quedaba pegado al borde izquierdo.
        int caben = MedidaDeTexto.CaracteresPorLinea(1.2f, 0.10f);

        Assert.AreEqual(240, caben,
            "Si esto bajara a 60, el comentario de entonces habría sido cierto y no habría "
            + "habido defecto.");
        Assert.Greater(caben, 182,
            "182 es la línea más larga del texto del panel. Mientras quepa, nada se ajusta.");
    }

    [Test]
    public void ELDEFECTOLasLineasNormalesOcupabanUnaQuintaParteDelRect()
    {
        // Y DE AHÍ SALE EL «MUY A LA IZQUIERDA». Una línea de crédito típica son 40 caracteres.
        // Alineada a la izquierda dentro de un rect de 1.2 m centrado en la mirada, empieza
        // 60 cm a la izquierda y acaba antes del centro: todo el texto a un lado.
        float usa = MedidaDeTexto.AnchoDeColumna(0.10f, 40);

        Assert.AreEqual(0.20f, usa, 1e-6f);
        Assert.Less(usa, 1.2f / 4f, "Ocupaba menos de un cuarto del rect que tenía.");
    }

    [Test]
    public void ElAnchoDeLaColumnaYLosCaracteresPorLineaSonLaMismaCuentaAlReves()
    {
        float ancho = MedidaDeTexto.AnchoDeColumna(CuerpoDelPanel, CaracteresDelPanel);

        Assert.AreEqual(0.78f, ancho, 1e-6f,
            "Con cuerpo 0.26 y 60 caracteres, la columna mide 78 cm.");
        Assert.AreEqual(CaracteresDelPanel,
                        MedidaDeTexto.CaracteresPorLinea(ancho, CuerpoDelPanel),
            "Ida y vuelta: si no cuadran, uno de los dos lados del panel sale mal dimensionado.");
    }

    [Test]
    public void LaLetraDelPanelSeVeMASGrandeQueLaQueSeValidoEnElVisor()
    {
        // ES LA COMPROBACIÓN QUE FALTABA. Lo que decide si una letra se lee no es su cuerpo,
        // es el ángulo que ocupa, y el panel está MÁS CERCA que el Indicador: a igual cuerpo se
        // vería más grande. Estaba en la mitad del cuerpo, y aun así se comparaba con él.
        float panel = MedidaDeTexto.Em(CuerpoDelPanel) / DistanciaDelPanel;
        float indicador = MedidaDeTexto.Em(CuerpoDelIndicador) / DistanciaDelIndicador;

        Assert.Greater(panel, indicador,
            "El panel tiene que verse al menos como el Indicador, que es lo único validado.");

        float antes = MedidaDeTexto.Em(0.10f) / DistanciaDelPanel;
        Assert.Less(antes, indicador,
            "El valor viejo se veía MÁS PEQUEÑO que lo validado, estando más cerca. Eso es lo "
            + "que se reportó como «muy pequeño».");
    }

    [Test]
    public void LoQueDecideEsElANGULOYNoElCuerpo()
    {
        // El Indicador es la referencia porque alguien se puso el visor y lo leyo. Su angulo es
        // el patron: 2 cm a 1.64 m.
        Assert.AreEqual(0.020f / 1.64f, MedidaDeTexto.AnguloValidado, 1e-6f);
        Assert.AreEqual(MedidaDeTexto.AnguloValidado,
                        MedidaDeTexto.AnguloDeLaLetra(CuerpoDelIndicador, DistanciaDelIndicador),
                        1e-6f);

        // El mismo cuerpo mas lejos se ve mas pequeno. Es la cuenta que faltaba cuando se
        // comparaba un cuerpo con otro sin mirar a que distancia estaba cada uno.
        Assert.Less(MedidaDeTexto.AnguloDeLaLetra(CuerpoDelPanel, 3f),
                    MedidaDeTexto.AnguloDeLaLetra(CuerpoDelPanel, 1.5f));
        Assert.AreEqual(0f, MedidaDeTexto.AnguloDeLaLetra(CuerpoDelPanel, 0f), 1e-6f,
            "Sin distancia no hay angulo, y dividir por cero dejaria el panel en NaN.");
    }

    [Test]
    public void ALEJARLOTIENETECHOYElTechoEsLoQueSeValido()
    {
        // ALEJAR UN PANEL ES LA SALIDA PARA UN BLOQUE DEMASIADO ALTO, pero no es gratis: la letra
        // se ve mas pequena. El techo es la distancia a la que iguala el angulo del Indicador.
        float techo = MedidaDeTexto.DistanciaMaximaLegible(CuerpoDelPanel);

        Assert.AreEqual(2.132f, techo, 1e-3f,
            "Con cuerpo 0.26 se puede llegar a 2.13 m sin bajar de lo validado.");
        Assert.AreEqual(MedidaDeTexto.AnguloValidado,
                        MedidaDeTexto.AnguloDeLaLetra(CuerpoDelPanel, techo), 1e-6f);
        Assert.Greater(techo, DistanciaDelPanel,
            "Si el techo cayera por debajo de la distancia de lectura, el cuerpo del panel seria "
            + "demasiado pequeno para empezar.");

        // Y el techo del propio Indicador es su distancia: no se puede alejar nada.
        Assert.AreEqual(DistanciaDelIndicador,
                        MedidaDeTexto.DistanciaMaximaLegible(CuerpoDelIndicador), 1e-3f);
    }

    // ------------------------------------------------------------------------ renglones

    [Test]
    public void UnaLineaQueCabeOcupaUnRenglon()
    {
        Assert.AreEqual(1, MedidaDeTexto.RenglonesQueOcupa("Skyboxes por Kenney", 60));
    }

    [Test]
    public void LosSaltosQueElTextoTraeSonCortesDuros()
    {
        // La atribución es una lista: una línea por obra, porque es lo que exige la licencia.
        Assert.AreEqual(3, MedidaDeTexto.RenglonesQueOcupa("uno\ndos\ntres", 60));
    }

    [Test]
    public void LosRenglonesVACIOSTambienOcupan()
    {
        // Los huecos entre apartados son parte del alto. Sin contarlos, el rect sale corto y un
        // bloque centrado se desborda por abajo.
        Assert.AreEqual(3, MedidaDeTexto.RenglonesQueOcupa("uno\n\ndos", 60));
    }

    [Test]
    public void SeAjustaPORPALABRASYNODividiendoElLargo()
    {
        // TMP es voraz: llena el renglón hasta donde cabe la palabra entera. Diecinueve
        // caracteres en columna de 10 son dos renglones -«palabra» y «larguisima»-, y dividir
        // 19 entre 10 daría 1.9, o sea uno, y el alto saldría corto.
        Assert.AreEqual(2, MedidaDeTexto.RenglonesQueOcupa("palabra larguisima", 10));
    }

    [Test]
    public void UnaPalabraMasLargaQueLaColumnaSePARTE()
    {
        // Caso real: las URLs de las licencias.
        Assert.AreEqual(3, MedidaDeTexto.RenglonesQueOcupa("https://creativecommons.org/x", 10));
    }

    [Test]
    public void ElAltoDelBloqueCreceConElTexto()
    {
        float diez = MedidaDeTexto.AltoDeBloque(CuerpoDelPanel, 10);
        float veinte = MedidaDeTexto.AltoDeBloque(CuerpoDelPanel, 20);

        Assert.AreEqual(diez * 2f, veinte, 1e-6f);
        Assert.AreEqual(MedidaDeTexto.Em(CuerpoDelPanel) * MedidaDeTexto.Interlinea * 10f,
                        diez, 1e-6f);
    }

    [Test]
    public void UnTextoVacioNoOcupaRenglones()
    {
        Assert.AreEqual(0, MedidaDeTexto.RenglonesQueOcupa("", 60));
        Assert.AreEqual(0, MedidaDeTexto.RenglonesQueOcupa(null, 60));
    }

    [Test]
    public void UnaColumnaDeCeroCaracteresNoCuelgaElCalculo()
    {
        // No debería pasar -el campo tiene un valor por defecto-, pero un cero en el inspector
        // con un bucle de ajuste dentro deja la aplicación colgada en Awake, sin pantalla y sin
        // mensaje. En el visor eso se ve como un visor negro.
        Assert.AreEqual(3, MedidaDeTexto.RenglonesQueOcupa("abc", 0));
        Assert.AreEqual(0, MedidaDeTexto.CaracteresPorLinea(1.0f, 0f));
    }
}
