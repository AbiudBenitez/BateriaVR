using NUnit.Framework;
using UnityEngine;

/// Donde se coloca un panel para que se lea. Es aritmetica sobre vectores: no sabe de escena.
///
/// CADA PRUEBA DE AQUI ES UN PASO DEL DEFECTO QUE SE REPORTO DOS VECES. La pantalla de
/// informacion se colocaba sobre la raiz del kit, que esta en Vector3.zero, que es donde esta el
/// jugador: a distancia horizontal CERO. Primero se reporto como "sigue de lado" -un bloque de
/// 1.2 m visto desde dentro no tiene centro- y despues, tras cambiar la alineacion, como "sigue
/// volteado" -con distancia cero el giro que lo encara no tiene direccion que usar, asi que no
/// gira, y el texto mira al +Z del mundo: visto por detras se lee al espejo.
///
/// Cambiar la alineacion no lo arreglo porque la alineacion nunca fue el problema. Lo era el
/// VALOR del ancla, y eso no se ve leyendo la formula: se ve comprobando la cuenta.
public class MiradorTests
{
    static readonly Vector3 Ojos = new Vector3(0f, 1.55f, 0f);

    [Test]
    public void ElPanelQuedaAlaDistanciaPedidaYNoEncimaDelJugador()
    {
        // EL DEFECTO, EN UNA LINEA. Antes la distancia horizontal era cero.
        Vector3 donde = Mirador.Donde(Ojos, Vector3.forward);

        Vector3 llano = donde - Ojos;
        llano.y = 0f;
        Assert.AreEqual(Mirador.Distancia, llano.magnitude, 1e-3f,
            "El panel tiene que quedar por delante del jugador, no sobre su cabeza.");
    }

    [Test]
    public void MirarAlSUELONoPoneElPanelEnElSuelo()
    {
        // ES EL CASO NORMAL, NO EL RARO: con el visor puesto se mira al kit, que esta abajo. Si
        // la vertical de la mirada contara, el panel caeria a los pies.
        Vector3 donde = Mirador.Donde(Ojos, new Vector3(0f, -0.9f, 0.1f).normalized);

        Assert.AreEqual(Ojos.y + Mirador.Desnivel, donde.y, 1e-3f,
            "La altura la fija el desnivel respecto de los ojos, no hacia donde se mira.");

        Vector3 llano = donde - Ojos;
        llano.y = 0f;
        Assert.AreEqual(Mirador.Distancia, llano.magnitude, 1e-3f);
    }

    [Test]
    public void MirarJustoHaciaABAJONoDejaElPanelSinSitio()
    {
        // Mirando a plomo no hay direccion horizontal. Sin red, el panel caeria otra vez encima
        // del jugador y volveria el defecto entero.
        foreach (var mirada in new[] { Vector3.down, Vector3.up })
        {
            Vector3 donde = Mirador.Donde(Ojos, mirada);
            Vector3 llano = donde - Ojos;
            llano.y = 0f;

            Assert.AreEqual(Mirador.Distancia, llano.magnitude, 1e-3f,
                $"Mirando a {mirada} el panel se quedo sin distancia.");
        }
    }

    [Test]
    public void ElPanelSigueLaDIRECCIONEnQueSeMira()
    {
        // Girado a la derecha, el panel aparece a la derecha: se abre donde se estaba mirando y
        // no en una direccion fija del mundo.
        Vector3 aLaDerecha = Mirador.Donde(Ojos, Vector3.right);
        Assert.Greater(aLaDerecha.x, 1f);
        Assert.AreEqual(0f, aLaDerecha.z, 1e-3f);

        Vector3 alFrente = Mirador.Donde(Ojos, Vector3.forward);
        Assert.Greater(alFrente.z, 1f);
        Assert.AreEqual(0f, alFrente.x, 1e-3f);
    }

    [Test]
    public void ElPanelQuedaUnPocoPorDebajoDeLosOjos()
    {
        // Leer con la barbilla levantada cansa en segundos, y con un visor puesto pesa de verdad.
        Vector3 donde = Mirador.Donde(Ojos, Vector3.forward);
        Assert.Less(donde.y, Ojos.y, "El panel no deberia quedar por encima de la mirada.");
        Assert.Greater(donde.y, Ojos.y - 0.4f, "Tampoco a la altura del pecho.");
    }

    [Test]
    public void ElGiroEncaraElPanelYNoLoDejaDeESPALDAS()
    {
        // LA SEGUNDA MITAD DEL DEFECTO. El texto se dibuja mirando a su propio +Z, asi que para
        // leerlo de frente ese +Z tiene que apuntar lejos de la camara. Con la direccion al
        // reves se ve el revés del texto, que es lo que se reporto como "volteado".
        Vector3 panel = Mirador.Donde(Ojos, Vector3.forward);
        Quaternion giro = Mirador.Encarando(panel, Ojos);

        Vector3 suFrente = giro * Vector3.forward;
        Vector3 deLaCamaraAlPanel = panel - Ojos;
        deLaCamaraAlPanel.y = 0f;

        Assert.Greater(Vector3.Dot(suFrente, deLaCamaraAlPanel.normalized), 0.99f,
            "El frente del texto tiene que apuntar en el mismo sentido en que se lo mira.");
    }

    [Test]
    public void ElGiroNoSeINCLINAAunqueElPanelEsteMasAltoOMasBajo()
    {
        // Inclinarlo para seguir la cabeza lo deja torcido en cuanto el jugador mira hacia abajo
        // al kit, que es la mayor parte del tiempo.
        Quaternion giro = Mirador.Encarando(new Vector3(0f, 0.2f, 2f), Ojos);
        Vector3 suFrente = giro * Vector3.forward;

        Assert.AreEqual(0f, suFrente.y, 1e-3f, "El panel se inclino.");
    }

    [Test]
    public void SinDireccionElGiroNoInventaNada()
    {
        // No deberia ocurrir colocando con Donde, pero quien llama puede colocar a mano, y una
        // rotacion inventada es peor que ninguna: al menos la identidad es predecible.
        Assert.AreEqual(Quaternion.identity, Mirador.Encarando(Ojos, Ojos));
    }

    // ------------------------------------------------- despejar la fila de pads del menu

    // La fila del menu, tal como la construye ConstruirMenu: cinco pads a 0.95 m de alto, 0.55 m
    // de radio y 0.12 m de radio util. Es el unico estorbo que queda encendido en el estado Info
    // -el kit y el pad del modo libre se apagan, ver FlujoApp.Entrar-.
    const float AlturaDeLaFila = 0.95f;
    const float RadioDeLaFila = 0.55f;
    const float RadioDelPadDeMenu = 0.12f;

    /// Cuantos grados bajo la mirada queda el BORDE SUPERIOR de la fila de pads, vista desde unos
    /// ojos a esa altura y a ese radio. Positivo hacia abajo.
    static float ElevacionDeLaFila(float ojos, float radio)
    {
        float caida = ojos - AlturaDeLaFila;
        float distancia = Mathf.Sqrt(radio * radio + caida * caida);
        float centro = Mathf.Atan2(caida, radio) * Mathf.Rad2Deg;

        // El pad es un disco tumbado: visto en escorzo su alto aparente es el radio por el seno
        // de la elevacion, no el radio entero.
        float medio = RadioDelPadDeMenu * Mathf.Sin(centro * Mathf.Deg2Rad);
        return centro - Mathf.Atan2(medio, distancia) * Mathf.Rad2Deg;
    }

    /// Cuantos grados bajo la mirada queda el borde inferior de un bloque de texto.
    static float ElevacionDelBorde(float alto, float distancia, float desnivel = Mirador.Desnivel)
    {
        float caida = Mathf.Abs(desnivel) + alto * 0.5f;
        return Mathf.Atan2(caida, distancia) * Mathf.Rad2Deg;
    }

    [Test]
    public void ELDEFECTOElPanelDeINFORMACIONLlegabaHastaDondeEstanLosPADS()
    {
        // LA CAUSA, EN DOS NUMEROS. El panel son 36 renglones -mas uno de holgura- de cuerpo
        // 0.26: 1.15 m de alto. A los 1.2 m que estaban escritos a mano, su borde inferior cae
        // 31 grados bajo la mirada.
        float alto = MedidaDeTexto.AltoDeBloque(0.26f, 37);
        Assert.AreEqual(1.154f, alto, 1e-3f);

        float borde = ElevacionDelBorde(alto, 1.2f);
        Assert.AreEqual(31.2f, borde, 0.5f);

        // Y ahi arriba llega la fila de pads en cuanto el jugador no esta en la postura nominal:
        // con la cabeza algo mas baja, o dando un paso atras.
        Assert.Less(ElevacionDeLaFila(1.35f, RadioDeLaFila), borde,
            "Con los ojos a 1.35 m la fila de pads sube por encima del borde del panel.");
        Assert.Less(ElevacionDeLaFila(1.55f, 0.90f), borde,
            "Dando un paso atras la fila sube igual, estando de pie: el panel se coloca "
            + "respecto de la cabeza y los pads estan clavados en el mundo.");
    }

    [Test]
    public void ElPanelSeABREMASLEJOSCuandoElBloqueEsALTO()
    {
        float alto = MedidaDeTexto.AltoDeBloque(0.26f, 37);
        float distancia = Mirador.DistanciaQueDespeja(alto);

        Assert.Greater(distancia, Mirador.Distancia,
            "Un bloque de metro y pico no puede abrirse a la distancia de lectura minima.");
        Assert.AreEqual(Mirador.ElevacionLibre, ElevacionDelBorde(alto, distancia), 0.1f,
            "La distancia es justo la que pone el borde inferior en la elevacion libre.");
    }

    [Test]
    public void ALaDistanciaCalculadaLaFilaDePadsYaNoTAPAElTexto()
    {
        // ES LA PRUEBA DE LO QUE SE REPORTO. A la distancia nueva el borde del panel queda por
        // encima de la fila en las tres posturas: la nominal, la cabeza baja y el paso atras.
        float alto = MedidaDeTexto.AltoDeBloque(0.26f, 37);
        float borde = ElevacionDelBorde(alto, Mirador.DistanciaQueDespeja(alto));

        foreach (var (ojos, radio, postura) in new[]
        {
            (1.55f, 0.55f, "de pie, en el sitio"),
            (1.35f, 0.55f, "con la cabeza baja"),
            (1.55f, 0.90f, "un paso atras"),
        })
        {
            Assert.Greater(ElevacionDeLaFila(ojos, radio), borde,
                $"La fila de pads sigue tapando el pie del panel {postura}.");
        }
    }

    [Test]
    public void UnBloqueCORTONoSeAlejaDeLaDistanciaDeLectura()
    {
        // El marcador son cuatro renglones. Alejarlo seria encoger la letra sin ganar nada: no
        // hay nada abajo que estorbe porque el bloque no baja hasta ahi.
        Assert.AreEqual(Mirador.Distancia,
                        Mirador.DistanciaQueDespeja(MedidaDeTexto.AltoDeBloque(0.22f, 4)), 1e-4f);
        Assert.AreEqual(Mirador.Distancia, Mirador.DistanciaQueDespeja(0f), 1e-4f);
    }

    [Test]
    public void LaDistanciaYElDesnivelSeRESPETANCuandoSePiden()
    {
        Vector3 donde = Mirador.Donde(Ojos, Vector3.forward, distancia: 2.5f, desnivel: 0.3f);

        Assert.AreEqual(2.5f, donde.z, 1e-3f);
        Assert.AreEqual(Ojos.y + 0.3f, donde.y, 1e-3f);
    }
}
