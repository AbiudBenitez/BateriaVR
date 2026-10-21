using NUnit.Framework;
using UnityEngine;

/// Comprueba la medida de guiñada del aviso periférico.
///
/// Es la parte que ya se equivocó una vez. Las siete piezas del kit caen entre 39 y 58 grados
/// POR DEBAJO del horizonte, así que un ángulo medido en tres dimensiones da valores grandes
/// para piezas que están centradas: la primera versión encendía el borde de forma permanente
/// sobre la tarola, que es la pieza más central que hay.
public class AvisoPerifericoTests
{
    GameObject ojoGO, padGO;
    Transform ojo;
    DrumPad pad;

    [SetUp]
    public void Preparar()
    {
        ojoGO = new GameObject("Ojo");
        ojoGO.transform.position = new Vector3(0f, 1.55f, 0f);   // altura de ojos del proyecto
        ojo = ojoGO.transform;

        padGO = new GameObject("Pad");
        pad = padGO.AddComponent<DrumPad>();
    }

    [TearDown]
    public void Limpiar()
    {
        Object.DestroyImmediate(ojoGO);
        Object.DestroyImmediate(padGO);
    }

    /// Coloca el pad como lo hace ConstruirKit: azimut, radio y altura.
    void Colocar(float grados, float radio, float altura)
    {
        float a = grados * Mathf.Deg2Rad;
        padGO.transform.position =
            new Vector3(Mathf.Sin(a) * radio, altura, Mathf.Cos(a) * radio);
    }

    [Test]
    public void LaTarolaNoCuentaComoFueraDeLaVista()
    {
        // La tarola esta al frente y 57.7 grados por debajo de los ojos. Un angulo en tres
        // dimensiones daria 57.7 y encenderia el aviso sobre la pieza mas central del kit.
        Colocar(0f, 0.50f, 0.76f);

        Assert.AreEqual(0f, AvisoPeriferico.GuinadaHacia(ojo, pad), 0.01f,
            "La tarola esta al frente: su guinada es cero por mucho que este abajo.");
    }

    [Test]
    public void ElCrashQuedaALaIzquierda()
    {
        Colocar(-79f, 0.60f, 1.02f);

        Assert.AreEqual(-79f, AvisoPeriferico.GuinadaHacia(ojo, pad), 0.5f);
    }

    [Test]
    public void ElTomBajoQuedaALaDerecha()
    {
        Colocar(79f, 0.60f, 0.76f);

        Assert.AreEqual(79f, AvisoPeriferico.GuinadaHacia(ojo, pad), 0.5f);
    }

    [Test]
    public void LasPiezasDeDentroDelCampoNoLleganAlUmbral()
    {
        // 43 grados es el umbral de encendido. El tom alto y el bombo estan a 39: tienen que
        // quedarse por debajo, o un temblor de cabeza haria titilar el aviso de una pieza que
        // se esta viendo.
        Colocar(-39f, 0.50f, 0.76f);
        Assert.Less(Mathf.Abs(AvisoPeriferico.GuinadaHacia(ojo, pad)), 43f);

        Colocar(39f, 0.50f, 0.76f);
        Assert.Less(Mathf.Abs(AvisoPeriferico.GuinadaHacia(ojo, pad)), 43f);
    }

    [Test]
    public void BajarLaCabezaAcercaLaPiezaAlCentroSinMeterlaEnElCampo()
    {
        // La guinada se mide EN ESPACIO DE CAMARA, y es correcto que cambie con la
        // inclinacion: la pantalla gira con la cabeza, y lo que decide que borde se ilumina
        // es el borde de la PANTALLA. Bajando la barbilla 45 grados, el crash -que esta abajo
        // y a la izquierda- se acerca al centro en horizontal: pasa de 79 a 52 grados.
        //
        // Lo que NO puede pasar es que se meta dentro del umbral, porque entonces el aviso se
        // apagaria justo en la postura normal de tocar.
        Colocar(-79f, 0.60f, 1.02f);
        float dePie = AvisoPeriferico.GuinadaHacia(ojo, pad);

        ojo.rotation = Quaternion.Euler(45f, 0f, 0f);
        float mirandoAbajo = AvisoPeriferico.GuinadaHacia(ojo, pad);

        Assert.Less(Mathf.Abs(mirandoAbajo), Mathf.Abs(dePie),
            "Al bajar la cabeza la pieza se acerca al centro en horizontal.");
        Assert.Greater(Mathf.Abs(mirandoAbajo), 43f,
            "Pero sigue fuera del campo: el aviso no puede apagarse en la postura de tocar.");
        Assert.Less(mirandoAbajo, 0f, "Y sigue siendo del lado izquierdo.");
    }

    [Test]
    public void GirarLaCabezaMeteLaPiezaEnElCampo()
    {
        // Mirando al crash, el crash deja de estar fuera de la vista. Es lo que el aviso
        // viene a conseguir: una vez conseguido, tiene que apagarse.
        Colocar(-79f, 0.60f, 1.02f);
        ojo.rotation = Quaternion.Euler(0f, -79f, 0f);

        Assert.AreEqual(0f, AvisoPeriferico.GuinadaHacia(ojo, pad), 0.5f);
    }

    [Test]
    public void UnaPiezaALaEspaldaDaMasDeNoventa()
    {
        Colocar(0f, 0.50f, 0.76f);
        ojo.rotation = Quaternion.Euler(0f, 180f, 0f);

        Assert.Greater(Mathf.Abs(AvisoPeriferico.GuinadaHacia(ojo, pad)), 170f);
    }
}
