using System;

/// Cuánto hay que sostener una frase para que se alcance a leer en el visor.
///
/// EXISTE PORQUE LA PAUSA ESTABA FIJA EN 1.5 s. Servía cuando el rótulo decía tres o cuatro
/// palabras, que es lo que dice durante un intento. No sirve para la frase de presentación, que
/// explica el paso antes de demostrarlo: «Puedes golpear con tres fuerzas distintas: suave,
/// medio y fuerte. Prueba cada una» son trece palabras, y en 1.5 s no se leen.
///
/// 0.35 s por palabra son unas 170 palabras por minuto, que es lectura silenciosa normal con
/// margen para la peor resolución de texto del visor. El mínimo se conserva para las frases
/// cortas: por debajo de segundo y medio, una pausa deja de leerse como una pausa y el tutorial
/// «simplemente inicia», que es lo que ya se reportó una vez.
public static class Lectura
{
    /// Por debajo de esto una pausa no se percibe como pausa.
    public const float MinimoSegundos = 1.5f;

    public const float SegundosPorPalabra = 0.35f;

    /// Palabras de la frase.
    ///
    /// Separa por cualquier espacio en blanco, **saltos de línea incluidos**: el rótulo del
    /// tutorial compone `$"{n} de 4\n{frase}"`, así que una frase con salto es el caso normal y
    /// no el raro. Los espacios de más no cuentan como palabras y la puntuación no inventa
    /// ninguna.
    public static int Palabras(string frase)
    {
        if (frase == null) return 0;

        int palabras = 0;
        bool dentroDePalabra = false;
        foreach (char c in frase)
        {
            if (char.IsWhiteSpace(c))
            {
                dentroDePalabra = false;
            }
            else if (!dentroDePalabra)
            {
                dentroDePalabra = true;
                palabras++;
            }
        }
        return palabras;
    }

    /// Segundos que hay que sostener la frase. Nunca menos de `MinimoSegundos`.
    ///
    /// Una frase nula o vacía devuelve el mínimo: no hay nada que leer, pero la pausa entre
    /// pasos sigue haciendo falta.
    public static float Segundos(string frase)
    {
        return Math.Max(MinimoSegundos, Palabras(frase) * SegundosPorPalabra);
    }
}
