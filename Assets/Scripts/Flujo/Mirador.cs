using UnityEngine;

/// Dónde poner un panel para que se pueda leer.
///
/// EXISTE POR UN DEFECTO QUE SE VEÍA RARÍSIMO Y TENÍA UNA CAUSA ABURRIDA. La pantalla de
/// información se colocaba en `ancla.position + up * altura`, con el ancla puesta en la raíz del
/// kit. Y `ConstruirKit` fija esa raíz en `Vector3.zero`, que es exactamente donde está el
/// jugador: el panel aparecía sobre la cabeza del propio jugador, a distancia horizontal CERO.
///
/// De ahí salían las dos cosas que se reportaron. Primero «sigue de lado», porque un bloque de
/// texto de 1.2 m visto desde dentro no tiene centro. Y después «sigue volteado», porque el giro
/// que lo encara calcula la dirección jugador→panel, y con distancia horizontal cero esa
/// dirección no existe: el `if` que la protege no gira nada y el texto se queda mirando al +Z del
/// mundo. Al mirar hacia el kit, que está en +Z, se le ve el revés — y un texto por detrás se lee
/// al espejo.
///
/// La alineación no era el problema, y cambiarla no lo arregló: por eso volvió a reportarse.
///
/// LO QUE SE ARREGLA ES LA DISTANCIA, no el giro. Un panel colocado a metro y pico por delante
/// de donde mira el jugador siempre tiene una dirección válida, así que el giro no tiene casos
/// degenerados que esquivar. Es C# plano para que esa cuenta se compruebe sin visor: la cuenta es
/// justo lo que estaba mal, y era invisible leyendo el código porque el error estaba en el VALOR
/// del ancla, no en la fórmula.
public static class Mirador
{
    /// Distancia a la que se lee cómodo un panel de texto, en metros.
    ///
    /// El kit está a 0.50–0.60 m y el rótulo del tutorial a 0.87 m. Un panel de párrafos va más
    /// lejos: más cerca hay que mover la cabeza para barrer la línea, y eso es lo que ya se
    /// reportó del rótulo cuando iba en una sola línea larga.
    public const float Distancia = 1.2f;

    /// Cuánto por debajo de la línea de los ojos, en metros.
    ///
    /// Leer con la cabeza ligeramente baja es la postura natural; leer con la barbilla levantada
    /// cansa en segundos y con un visor puesto pesa de verdad.
    public const float Desnivel = -0.15f;

    /// Dónde colocar el panel: por delante de donde mira la cámara, a `Distancia`.
    ///
    /// SOLO CUENTA LA DIRECCIÓN HORIZONTAL de la mirada. Si contara la vertical, mirar al suelo
    /// —que es lo que se hace al tocar— pondría el panel en el suelo, y mirar arriba lo pondría
    /// en el cielo. La altura la fija el desnivel respecto de los ojos, no hacia dónde se mira.
    public static Vector3 Donde(Vector3 camara, Vector3 mirada,
                                float distancia = Distancia, float desnivel = Desnivel)
    {
        Vector3 plano = new Vector3(mirada.x, 0f, mirada.z);

        // MIRANDO JUSTO ARRIBA O ABAJO NO HAY DIRECCIÓN HORIZONTAL, y es un caso real: con el
        // visor puesto se mira al kit, que está abajo. Sin esto, el panel caería encima del
        // jugador y volvería el defecto que esta clase existe para cerrar.
        if (plano.sqrMagnitude < 1e-6f) plano = Vector3.forward;

        return camara + plano.normalized * distancia + Vector3.up * desnivel;
    }

    /// Elevación, en grados bajo la mirada, por debajo de la cual un panel se mete en la fila de
    /// pads del menú.
    ///
    /// SALE DE LA GEOMETRÍA DE LA FILA, no es un gusto. Los cinco pads del menú están a 0.95 m de
    /// alto, 0.55 m de radio y miden 0.12 m de radio útil (ver `ConstruirMenu`). Vistos desde unos
    /// ojos a 1.55 m, el borde superior de esa fila queda 41° bajo la mirada; y ahí está la
    /// trampa, porque esa cifra NO ES FIJA: el panel se coloca respecto de la cabeza y los pads
    /// están clavados en el mundo, así que cada centímetro que el jugador baja la cabeza o cada
    /// paso que da hacia atrás SUBE la fila dentro del campo de visión. Con la cabeza a 1.35 m el
    /// borde llega a 30°, y dando un paso atrás —radio 0.90 en vez de 0.55— llega a 30° estando
    /// de pie.
    ///
    /// Se toma 25° para que el margen aguante esas dos posturas en vez de solo la nominal. Es lo
    /// que se reportó: «el pad de menú tapaba un poco la info de hasta abajo».
    public const float ElevacionLibre = 25f;

    /// A qué distancia hay que abrir un bloque de `alto` metros para que su borde INFERIOR no baje
    /// de `elevacionGrados` bajo la mirada.
    ///
    /// ES LA MISMA IDEA QUE EL ANCHO DEL PANEL DE INFORMACIÓN: el número no se escribe a mano, se
    /// deriva de lo que mide el texto. Un bloque alto tapado por los pads y un bloque estrecho
    /// pegado al borde izquierdo son el mismo defecto —una medida elegida aparte de la otra—, y
    /// este proyecto ya lo pagó tres veces en la misma pantalla.
    ///
    /// La cuenta: el borde inferior cae `|desnivel| + alto/2` por debajo de los ojos, así que
    /// alejarlo reparte esa caída sobre más distancia y el ángulo baja. Nunca devuelve menos de
    /// `Distancia`: un bloque corto no tiene por qué acercarse más de lo que se validó leyendo.
    public static float DistanciaQueDespeja(float alto, float desnivel = Desnivel,
                                            float elevacionGrados = ElevacionLibre)
    {
        float caida = Mathf.Abs(desnivel) + Mathf.Max(0f, alto) * 0.5f;
        float tangente = Mathf.Tan(Mathf.Clamp(elevacionGrados, 1f, 89f) * Mathf.Deg2Rad);

        return Mathf.Max(Distancia, caida / tangente);
    }

    /// Cómo girar el panel para que se lea de frente.
    ///
    /// Gira solo en horizontal: inclinarlo para seguir la cabeza lo deja torcido en cuanto el
    /// jugador mira hacia abajo, que es la mayor parte del tiempo. Devuelve la identidad si no
    /// hay dirección —no debería pasar colocando con `Donde`, pero quien llama puede colocar a
    /// mano.
    public static Quaternion Encarando(Vector3 panel, Vector3 camara)
    {
        Vector3 d = panel - camara;
        d.y = 0f;
        return d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d, Vector3.up)
                                      : Quaternion.identity;
    }
}
