using System;

/// Estadísticas de una sesión de juego.
///
/// Dos funciones separadas a propósito, porque miden cosas distintas:
///
///   Calcular()          trabaja sobre los DESFASES contra la rejilla del beatmap, y dice qué
///                       tan parejo se pega el usuario al patrón.
///   ConstanciaPulsoMs() trabaja sobre los INTERVALOS entre golpes consecutivos, y dice qué
///                       tan estable es su pulso propio.
///
/// No son lo mismo: se puede ir treinta milisegundos atrasado todo el tiempo y tener un pulso
/// perfectamente estable. La primera lo castigaría y la segunda no.
public static class SessionStats
{
    [Serializable]
    public struct Resumen
    {
        public int n;
        public double mediaMs;
        public double medianaMs;
        public double p90Ms;
        public double desviacionMs;
        public double minMs;
        public double maxMs;
    }

    /// Estadísticas de los primeros `n` elementos de `desfasesMs`.
    ///
    /// Se pasa `n` aparte porque el arreglo se reserva entero en Awake y solo se llena en
    /// parte: los ceros del final no son golpes y no deben entrar en la media.
    public static Resumen Calcular(double[] desfasesMs, int n)
    {
        var r = new Resumen();
        if (desfasesMs == null || n <= 0) return r;   // sesión sin golpes: ceros, no excepción
        if (n > desfasesMs.Length) n = desfasesMs.Length;

        r.n = n;

        var orden = new double[n];
        Array.Copy(desfasesMs, orden, n);
        Array.Sort(orden);

        r.minMs = orden[0];
        r.maxMs = orden[n - 1];

        double suma = 0.0;
        for (int i = 0; i < n; i++) suma += orden[i];
        r.mediaMs = suma / n;

        r.medianaMs = n % 2 == 1
            ? orden[n / 2]
            : 0.5 * (orden[n / 2 - 1] + orden[n / 2]);

        r.p90Ms = Percentil(orden, 90.0);

        double acum = 0.0;
        for (int i = 0; i < n; i++)
        {
            double d = orden[i] - r.mediaMs;
            acum += d * d;
        }
        // Desviación de la población, no muestral: se describe la sesión entera, no se infiere
        // de una muestra sobre algo mayor.
        r.desviacionMs = Math.Sqrt(acum / n);

        return r;
    }

    /// Desviación típica de los intervalos entre golpes consecutivos, en milisegundos.
    ///
    /// `instantesDsp` son los instantes de impacto en segundos del reloj DSP, en el orden en
    /// que ocurrieron. Devuelve 0 si no hay al menos dos golpes: un intervalo necesita dos.
    public static double ConstanciaPulsoMs(double[] instantesDsp, int n)
    {
        if (instantesDsp == null || n < 2) return 0.0;
        if (n > instantesDsp.Length) n = instantesDsp.Length;

        int cuantos = n - 1;
        double suma = 0.0;
        for (int i = 1; i < n; i++) suma += instantesDsp[i] - instantesDsp[i - 1];
        double media = suma / cuantos;

        double acum = 0.0;
        for (int i = 1; i < n; i++)
        {
            double d = (instantesDsp[i] - instantesDsp[i - 1]) - media;
            acum += d * d;
        }
        return Math.Sqrt(acum / cuantos) * 1000.0;
    }

    /// Percentil por interpolación lineal sobre un arreglo YA ORDENADO.
    static double Percentil(double[] ordenado, double p)
    {
        int n = ordenado.Length;
        if (n == 0) return 0.0;
        if (n == 1) return ordenado[0];

        double pos = (p / 100.0) * (n - 1);
        int bajo = (int)Math.Floor(pos);
        int alto = (int)Math.Ceiling(pos);
        if (bajo == alto) return ordenado[bajo];

        double frac = pos - bajo;
        return ordenado[bajo] * (1.0 - frac) + ordenado[alto] * frac;
    }
}
