using System;

/// Convierte el desfase de un golpe en un veredicto.
///
/// LAS VENTANAS VAN EN MILISEGUNDOS, NO EN FRACCIONES DE BEAT. Una ventana expresada como «un
/// dieciseisavo de pulso» se encoge al subir el tempo, y la precisión de una persona no escala
/// con el BPM: se acierta a ±30 ms a 60 BPM y a ±30 ms a 160. Atar la ventana al tempo
/// castigaría al jugador por una propiedad de la pista y no por su ejecución.
///
/// El ±25 por defecto no es arbitrario: es el criterio Go/No-Go del acta, y la medición del
/// hito dio un percentil 90 de +4.07 ms. La ventana es seis veces el error del sistema, de
/// modo que lo que se mide es al jugador y no al motor.
public static class HitJudge
{
    public enum Veredicto { Perfect, Good, Miss }

    public const double VentanaPerfectMs = 25.0;
    public const double VentanaGoodMs    = 60.0;

    /// `desfaseMs` es negativo si el golpe se adelantó al beat y positivo si se atrasó.
    public static Veredicto Juzgar(double desfaseMs, double perfectMs, double goodMs)
    {
        // Umbrales cruzados por error en el inspector no deben invertir la escala.
        if (goodMs < perfectMs) (perfectMs, goodMs) = (goodMs, perfectMs);

        // El valor absoluto hace la simetría: adelantarse y atrasarse valen lo mismo.
        double d = Math.Abs(desfaseMs);

        // <= y no <: quien clava la frontera no debe perder por un redondeo.
        if (d <= perfectMs) return Veredicto.Perfect;
        if (d <= goodMs)    return Veredicto.Good;
        return Veredicto.Miss;
    }

    public static Veredicto Juzgar(double desfaseMs) =>
        Juzgar(desfaseMs, VentanaPerfectMs, VentanaGoodMs);
}
