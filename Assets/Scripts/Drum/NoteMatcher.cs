using System;

/// Decide a qué nota se refiere un golpe.
///
/// Separado de HitJudge a propósito: juzgar es aritmética sobre un número, emparejar es una
/// búsqueda sobre una lista con estado. Mezclarlas obligaría a montar la lista entera para
/// probar una ventana de 25 ms.
///
/// Los tiempos van en SEGUNDOS del reloj DSP, que es donde viven tanto DrumHit.ImpactDsp como
/// MusicalClock.DspDelBeat. Así la comparación no pasa por el tempo.
public static class NoteMatcher
{
    /// Una nota a la espera de ser golpeada.
    public struct Pendiente
    {
        public double tiempo;          // instante del reloj DSP en que toca golpearla
        public DrumKitPiece pieza;
        public bool juzgada;           // ya se resolvió, por golpe o por Miss
    }

    /// Índice de la nota que corresponde al golpe, o -1 si ninguna.
    ///
    /// Un golpe sin nota candidata se IGNORA en lugar de penalizar. En un prototipo, castigar
    /// al jugador por tocar fuera del patrón frustra sin enseñar nada, y la batería tiene que
    /// seguir siendo tocable fuera del juego.
    public static int Elegir(Pendiente[] pendientes, double tiempoGolpe,
                             DrumKitPiece pieza, double ventanaSegundos)
    {
        if (pendientes == null || pendientes.Length == 0 || pieza == null) return -1;

        int mejor = -1;
        double menorDistancia = double.MaxValue;

        for (int i = 0; i < pendientes.Length; i++)
        {
            ref readonly Pendiente p = ref pendientes[i];
            if (p.juzgada) continue;
            if (p.pieza != pieza) continue;      // no se cruzan piezas, nunca

            double d = Math.Abs(p.tiempo - tiempoGolpe);
            if (d > ventanaSegundos) continue;
            if (d >= menorDistancia) continue;

            menorDistancia = d;
            mejor = i;
        }
        return mejor;
    }
}
