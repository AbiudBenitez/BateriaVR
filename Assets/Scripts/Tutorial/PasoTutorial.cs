/// Una cosa que el tutorial enseña.
///
/// Separar Registrar de Completo es lo que permite que un paso pida un golpe, seis o tres
/// niveles distintos sin que el guion sepa de cuál se trata.
public abstract class PasoTutorial
{
    /// Clave de la actividad que cierra, para el registro.
    public abstract string Id { get; }

    /// Anota un golpe del usuario.
    public abstract void Registrar(in GolpeTutorial golpe);

    /// Si el paso ya está cumplido.
    public abstract bool Completo { get; }

    /// Vuelve al estado inicial. Se llama antes de cada intento.
    public abstract void Reiniciar();
}
