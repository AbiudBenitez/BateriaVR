/// IT.2 — seguir el pulso.
///
/// Pide tres aciertos de cuatro notas, y cuenta Good como acierto. La cuarta nota llega cuando
/// el usuario lleva tres segundos de experiencia total: exigir Perfect ahí mide reflejos, no
/// comprensión. Tres de cuatro demuestra que entendió qué se le pide, que es lo que enseña.
public sealed class PasoSeguirPulso : PasoTutorial
{
    readonly int notas;
    readonly int aciertosNecesarios;
    int registrados;
    int aciertos;

    public PasoSeguirPulso(int notas, int aciertosNecesarios)
    {
        this.notas = notas;
        this.aciertosNecesarios = aciertosNecesarios;
    }

    public override string Id => "IT.2";
    public override bool Completo => aciertos >= aciertosNecesarios;

    /// Si ya no quedan notas por golpear. El conductor lo usa para cerrar el intento sin
    /// esperar el plazo entero: quedarse ocho segundos mirando una pista que ya terminó no
    /// enseña nada y alarga el tutorial sin motivo.
    public bool NotasAgotadas => registrados >= notas;

    public override int Progreso => aciertos;

    public override void Registrar(in GolpeTutorial golpe)
    {
        registrados++;
        if (golpe.Veredicto != HitJudge.Veredicto.Miss) aciertos++;
    }

    public override void Reiniciar()
    {
        registrados = 0;
        aciertos = 0;
    }
}
