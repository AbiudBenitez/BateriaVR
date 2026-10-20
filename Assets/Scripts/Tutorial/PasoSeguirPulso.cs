/// IT.2 — seguir el pulso.
///
/// Pide tres aciertos de ocho notas, y cuenta Good como acierto. Las ocho notas suenan mientras
/// el usuario toca: el metrónomo acompaña en vez de callarse, así que el paso mide
/// sincronización y no memoria.
///
/// LA PUERTA ES 3 DE 8, NO 3 DE 4. Con cuatro notas, la probabilidad de aprobar es una binomial
/// de muestra diminuta: hace falta acertar el 80% de las notas para aprobar con fiabilidad, y
/// eso es precisión de alguien con práctica. Con ocho notas basta acertar la mitad, y la ventana
/// sigue siendo ±60 ms — se mueve la nota de aprobación, no la regla de medir. Esa ventana es el
/// criterio Go/No-Go del acta y seis veces el error medido del sistema; tocarla rompería la
/// trazabilidad con el juego.
public sealed class PasoSeguirPulso : PasoTutorial
{
    readonly int notas;
    readonly int aciertosNecesarios;
    readonly string pieza;
    int registrados;
    int aciertos;
    bool ventanaCerrada;

    /// <param name="pieza">
    /// La pieza sobre la que se ensaya. Los golpes a otras piezas no cuentan ni a favor ni en
    /// contra: el paso anterior acaba de enseñar a recorrer las siete, así que el usuario llega
    /// entrenado para explorar, y contar esos golpes le quemaba el intento en dos segundos.
    /// Nula desactiva el filtro, que es lo que necesitan las pruebas.
    /// </param>
    public PasoSeguirPulso(int notas, int aciertosNecesarios, string pieza = null)
    {
        this.notas = notas;
        this.aciertosNecesarios = aciertosNecesarios;
        this.pieza = pieza;
    }

    public override string Id => "IT.2";
    public override bool Completo => aciertos >= aciertosNecesarios;

    /// Si ya no quedan notas por golpear.
    ///
    /// LO GOBIERNAN LOS BEATS, NO LOS GOLPES. Contar golpes cerraba el intento a los cuatro
    /// cualesquiera, incluidos los Miss y los de otras piezas: bastaba explorar un momento para
    /// perderlo sin haber intentado seguir el pulso una sola vez.
    public bool NotasAgotadas => ventanaCerrada || registrados >= notas;

    /// El conductor la llama cuando el acompañamiento terminó de sonar.
    public void CerrarVentana() => ventanaCerrada = true;

    public override int Progreso => aciertos;

    public override void Registrar(in GolpeTutorial golpe)
    {
        if (pieza != null && golpe.Pieza != pieza) return;

        registrados++;
        if (golpe.Veredicto != HitJudge.Veredicto.Miss) aciertos++;
    }

    public override void Reiniciar()
    {
        registrados = 0;
        aciertos = 0;
        ventanaCerrada = false;
    }
}
