/// Juzga un golpe contra los instantes en que se le esperaba.
///
/// Existe porque PasoSeguirPulso cuenta como acierto todo lo que no sea Miss: sin alguien que
/// produzca veredictos reales, el paso mediría que el usuario golpeó tres veces, no que
/// siguiera el pulso.
///
/// Los instantes van en tiempo DSP, el mismo reloj en el que viene DrumHit.ImpactDsp. Mezclar
/// relojes aquí metería justo la incertidumbre que el hito Go/No-Go de latencia vino a
/// eliminar.
public sealed class EcoRitmico
{
    readonly double[] esperados;
    readonly bool[] usados;
    readonly double ventanaPerfectMs;
    readonly double ventanaGoodMs;

    public EcoRitmico(double[] instantesEsperados, double ventanaPerfectMs, double ventanaGoodMs)
    {
        esperados = instantesEsperados ?? new double[0];
        usados = new bool[esperados.Length];
        this.ventanaPerfectMs = ventanaPerfectMs;
        this.ventanaGoodMs = ventanaGoodMs;
    }

    /// Veredicto del golpe, consumiendo el instante que empareja.
    public HitJudge.Veredicto Juzgar(double instanteDsp) => Juzgar(instanteDsp, out _);

    /// Igual, y además devuelve a cuántos milisegundos del instante esperado cayó el golpe.
    ///
    /// El desfase ya se calculaba aquí dentro para decidir el veredicto; lo que faltaba era
    /// sacarlo. Sin él, el registro guarda que un paso falló pero no si falló por 5 ms o por
    /// 300, y son diagnósticos opuestos: el primero es afinación, el segundo es que el usuario
    /// no entendió qué se le pedía.
    ///
    /// NEGATIVO ES ADELANTADO. Es el signo que importa: al seguir un pulso la gente golpea
    /// antes de tiempo, y si la media de la población sale en −60 ms el problema no es el
    /// usuario, es la rejilla contra la que se le mide.
    public HitJudge.Veredicto Juzgar(double instanteDsp, out double desfaseMs)
    {
        int mejor = -1;
        double mejorDesfase = 0.0;

        for (int i = 0; i < esperados.Length; i++)
        {
            if (usados[i]) continue;
            double d = (instanteDsp - esperados[i]) * 1000.0;
            if (mejor < 0 || System.Math.Abs(d) < System.Math.Abs(mejorDesfase))
            {
                mejor = i;
                mejorDesfase = d;
            }
        }

        desfaseMs = mejorDesfase;
        if (mejor < 0) return HitJudge.Veredicto.Miss;

        var v = HitJudge.Juzgar(mejorDesfase, ventanaPerfectMs, ventanaGoodMs);

        // El instante se consume solo si acertó. Un Miss no lo gasta: el usuario puede haber
        // golpeado a destiempo entre dos notas y todavía tener opción a las dos.
        if (v != HitJudge.Veredicto.Miss) usados[mejor] = true;
        return v;
    }
}
