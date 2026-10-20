/// El reloj de un intento del tutorial.
///
/// Recibe el tiempo transcurrido en vez de leerlo del motor. Es lo que permite probar sin
/// visor la regla que más importa aquí: que GOLPEAR NO REINICIA EL PLAZO.
///
/// Golpe() existe aunque no haga nada con el reloj. Tenerlo explícito deja constancia de que
/// la decisión fue deliberada y no un olvido: quien lea esto ve que los golpes llegan y que a
/// propósito no tocan el plazo.
public sealed class PlazoDeIntento
{
    readonly float duracion;
    float transcurrido;

    public PlazoDeIntento(float duracionSegundos)
    {
        duracion = duracionSegundos;
    }

    public bool Vencido => transcurrido >= duracion;

    public void Avanzar(float deltaSegundos) => transcurrido += deltaSegundos;

    /// El usuario GOLPEÓ, sin más. No reinicia el plazo.
    ///
    /// Si cualquier golpe lo reiniciara, alguien que no ha entendido y va machacando pads
    /// equivocados no agotaría nunca los tres intentos y se quedaría atrapado.
    public void Golpe() { }

    /// El usuario AVANZÓ: hizo algo que el paso no tenía todavía.
    ///
    /// Esto sí reinicia el plazo. Quien va lento pero acertando no debería perder el intento
    /// a mitad de recorrido: en el paso de recorrer el kit, tocar siete piezas con calma pasa
    /// de ocho segundos con facilidad, y se reiniciaba delante de alguien que lo estaba
    /// haciendo bien.
    ///
    /// La distincion entre golpear y avanzar es lo que resuelve los dos casos a la vez.
    public void Avance() => transcurrido = 0f;

    public void Reiniciar() => transcurrido = 0f;
}
