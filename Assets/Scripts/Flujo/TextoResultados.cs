/// Convierte las métricas de una sesión en frases.
///
/// Un número suelto no le dice nada a alguien que nunca ha tocado: «±31 ms» no se interpreta
/// sin referencia. El archivo JSON lleva los datos crudos para el informe; esto lleva la
/// lectura para el jugador. Sin la segunda, la métrica existe pero no le sirve a quien la
/// generó.
public static class TextoResultados
{
    /// Qué tan pegado al patrón se tocó.
    public static string Precision(double desviacionMs)
    {
        if (double.IsNaN(desviacionMs)) return "sin datos";
        if (desviacionMs <= 20.0) return "excelente";
        if (desviacionMs <= 40.0) return "bien";
        if (desviacionMs <= 70.0) return "regular";
        return "cuesta seguir";
    }

    /// Qué tan parejo fue el pulso propio.
    ///
    /// VOCABULARIO DISTINTO al de la precisión, a propósito. Son dos ejes independientes: se
    /// puede ir treinta milisegundos atrasado todo el rato y tener un pulso perfectamente
    /// estable. Compartir palabras haría que el panel pareciera repetir lo mismo dos veces.
    public static string Constancia(double desviacionMs)
    {
        if (double.IsNaN(desviacionMs)) return "sin datos";
        if (desviacionMs <= 20.0) return "muy estable";
        if (desviacionMs <= 40.0) return "estable";
        if (desviacionMs <= 70.0) return "irregular";
        return "muy irregular";
    }

    public static string Aciertos(int acertadas, int totales)
        => totales <= 0
           ? "No hubo notas que tocar"
           : $"Acertaste {acertadas} de {totales} notas";
}
