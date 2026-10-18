using System;

/// Estadísticas de una sesión de juego.
///
/// Dos funciones separadas a propósito, porque miden cosas distintas:
///
///   Calcular()          trabaja sobre los DESFASES contra la rejilla del beatmap, y dice qué
///                       tan parejo se pega el usuario al patrón.
///   ConstanciaPulsoMs() compara cada intervalo entre golpes con el intervalo que la partitura
///                       pedía, y dice qué tan estable es su pulso propio.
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

    /// Desviación típica del ERROR de cada intervalo respecto del que pedía la partitura.
    ///
    /// Se compara contra lo esperado y no contra el golpe anterior a secas. La primera versión
    /// hacía lo segundo, y en el visor dio entre 226 y 347 ms de «irregularidad» sobre un pulso
    /// de 500: cuando el jugador fallaba una nota, el intervalo siguiente valía 1000 ms en vez
    /// de 500 y la métrica lo contaba como pulso irregular. Medía los fallos, no la constancia.
    ///
    /// Restando el intervalo esperado, un hueco por nota fallada deja de pesar: se esperaba ese
    /// hueco. Lo que queda es la variación propia del jugador.
    ///
    /// `instantesDsp` son los instantes de impacto y `esperadosDsp` los de la nota que cada
    /// golpe acertó, ambos en segundos del reloj DSP y en el mismo orden. Devuelve 0 si no hay
    /// al menos dos golpes: un intervalo necesita dos.
    public static double ConstanciaPulsoMs(double[] instantesDsp, double[] esperadosDsp, int n)
    {
        if (instantesDsp == null || esperadosDsp == null || n < 2) return 0.0;
        n = Math.Min(n, Math.Min(instantesDsp.Length, esperadosDsp.Length));
        if (n < 2) return 0.0;

        int cuantos = n - 1;
        double suma = 0.0;
        for (int i = 1; i < n; i++)
        {
            double real = instantesDsp[i] - instantesDsp[i - 1];
            double debido = esperadosDsp[i] - esperadosDsp[i - 1];
            suma += real - debido;
        }
        double media = suma / cuantos;

        double acum = 0.0;
        for (int i = 1; i < n; i++)
        {
            double real = instantesDsp[i] - instantesDsp[i - 1];
            double debido = esperadosDsp[i] - esperadosDsp[i - 1];
            double d = (real - debido) - media;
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
