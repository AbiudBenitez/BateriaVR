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

    /// El usuario golpeó. NO reinicia el plazo, a propósito.
    public void Golpe() { }

    public void Reiniciar() => transcurrido = 0f;
}
