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

    [Test]
    public void LaDistanciaYElDesnivelSeRESPETANCuandoSePiden()
    {
        Vector3 donde = Mirador.Donde(Ojos, Vector3.forward, distancia: 2.5f, desnivel: 0.3f);

        Assert.AreEqual(2.5f, donde.z, 1e-3f);
        Assert.AreEqual(Ojos.y + 0.3f, donde.y, 1e-3f);
    }
}
