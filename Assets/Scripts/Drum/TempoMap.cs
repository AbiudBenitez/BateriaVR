using System;

/// Convierte entre segundos y beats.
///
/// Es una interfaz y no una fórmula suelta porque el acta describe el iso-principio: la sesión
/// mide el tempo espontáneo del usuario, arranca ahí y desciende hasta 60 BPM. Cuando llegue
/// esa rampa, se implementa otro TempoMap y nada de lo que lo consume cambia — ni el beatmap,
/// ni el marcador, ni las ventanas de precisión.
///
/// El coste de dejar la puerta abierta hoy son dos métodos en lugar de multiplicar por
/// bpm/60 repartido por el código.
public interface ITempoMap
{
    /// Beats transcurridos desde el inicio de la canción. Negativo antes del arranque.
    double SegundosABeats(double segundos);

    /// Segundos desde el inicio hasta ese beat. Inversa exacta de SegundosABeats.
    double BeatsASegundos(double beats);

    /// Tempo instantáneo en ese punto. Con tempo constante no depende del argumento.
    double BpmEn(double beats);
}

/// Tempo fijo durante toda la pieza. Es lo que entregan las pistas con BPM determinado.
public sealed class TempoConstante : ITempoMap
{
    readonly double bpm;
    readonly double segundosPorBeat;

    public TempoConstante(double bpm)
    {
        if (bpm <= 0.0 || double.IsNaN(bpm) || double.IsInfinity(bpm))
            throw new ArgumentOutOfRangeException(
                nameof(bpm), bpm,
                "El tempo debe ser mayor que cero. Un BPM de cero o negativo haría que la " +
                "conversión dividiera entre cero y la canción nunca avanzaría.");

        this.bpm = bpm;
        // Se precalcula: la conversión se llama una vez por frame y por nota visible.
        segundosPorBeat = 60.0 / bpm;
    }

    public double Bpm => bpm;
    public double SegundosPorBeat => segundosPorBeat;

    public double SegundosABeats(double segundos) => segundos / segundosPorBeat;
    public double BeatsASegundos(double beats) => beats * segundosPorBeat;
    public double BpmEn(double beats) => bpm;
}
