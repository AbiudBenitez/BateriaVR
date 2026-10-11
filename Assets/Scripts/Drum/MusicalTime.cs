using System;

/// Descompone una posición en beats en compás, pulso y subdivisión.
///
/// Separado de TempoMap a propósito: convertir tiempo y contar compases son preguntas
/// distintas. La conversión cambiará cuando llegue el tempo variable; la descomposición no.
public static class MusicalTime
{
    /// Posición dentro de la pieza, en términos musicales.
    public readonly struct Posicion
    {
        /// Compás, empezando en cero. Negativo antes del arranque de la canción.
        public readonly int Compas;

        /// Pulso dentro del compás. Siempre en [0, pulsosPorCompas).
        public readonly int Pulso;

        /// Fracción del pulso actual, en [0, 1). Es donde viven corcheas y semicorcheas.
        public readonly double Subdivision;

        public Posicion(int compas, int pulso, double subdivision)
        {
            Compas = compas;
            Pulso = pulso;
            Subdivision = subdivision;
        }

        /// Vuelve al beat absoluto. Inversa exacta de Descomponer.
        public double ABeat(int pulsosPorCompas) =>
            Compas * (double)pulsosPorCompas + Pulso + Subdivision;

        public override string ToString() =>
            $"compás {Compas}, pulso {Pulso}, +{Subdivision:F3}";
    }

    public static Posicion Descomponer(double beat, int pulsosPorCompas)
    {
        if (pulsosPorCompas < 1)
            throw new ArgumentOutOfRangeException(
                nameof(pulsosPorCompas), pulsosPorCompas,
                "Un compás necesita al menos un pulso.");

        // Math.Floor y no truncamiento: con beats negativos —la cuenta regresiva— truncar
        // hacia cero daría pulsos negativos y compases salteados alrededor del origen.
        double pulsoAbsoluto = Math.Floor(beat);
        double subdivision = beat - pulsoAbsoluto;

        int compas = (int)Math.Floor(pulsoAbsoluto / pulsosPorCompas);
        int pulso = (int)(pulsoAbsoluto - (double)compas * pulsosPorCompas);

        return new Posicion(compas, pulso, subdivision);
    }
}
