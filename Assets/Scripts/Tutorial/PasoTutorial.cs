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

    /// Cuánto se ha avanzado, en unidades que cada paso define.
    ///
    /// Sirve para saber si un golpe APORTÓ algo. El conductor compara el valor antes y después
    /// de registrar: si subió, hubo avance y el plazo se reinicia. Un paso que no distinga
    /// progreso puede devolver siempre cero, y entonces solo el reloj gobierna.
    public virtual int Progreso => Completo ? 1 : 0;

    /// Vuelve al estado inicial. Se llama antes de cada intento.
    public abstract void Reiniciar();
}
