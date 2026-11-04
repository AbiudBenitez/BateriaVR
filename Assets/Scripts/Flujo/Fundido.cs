using System;

/// El calendario de la cortinilla: cuánto negro hay en cada instante y cuándo se lee el texto.
///
/// ES C# PLANO, SIN ESCENA. La esfera negra, el material y el alfa los pone `Cortinilla`; lo
/// que se decide aquí es el *cuándo*, que es la única parte que se puede equivocar sin que se
/// note hasta que alguien se pone el visor. Un fundido que no cierra deja la aplicación en
/// gris, y un texto que entra sobre la escena a medio apagar es peor que no ponerlo.
///
/// EL FUNDIDO ES CORTO Y EL NEGRO ES LARGO. Un fundido lento en realidad virtual no se lee
/// como una despedida: se lee como un cuelgue, porque la imagen se apaga mientras el
/// seguimiento de cabeza sigue respondiendo, y esa es la combinación que tiene el visor cuando
/// algo falla de verdad. Lo que puede durar es el negro con el texto, que ya no es una
/// transición sino una pantalla.
public sealed class Fundido
{
    /// `Cerrando` es la despedida: se apaga la escena y después se lee el texto.
    /// `Abriendo` es la bienvenida: se lee el nombre sobre negro y después aparece la escena.
    public enum Sentido { Cerrando, Abriendo }

    /// Duración recomendada del fundido. Ver la nota de arriba sobre por qué es corta.
    public const float FundidoPorOmision = 0.5f;

    /// Duración recomendada del texto sobre negro.
    public const float TextoPorOmision = 1.8f;

    readonly Sentido sentido;
    readonly float fundido;
    readonly float texto;

    /// <param name="segundosDeFundido">
    /// Lo que tarda el negro en entrar o en salir. Puede ser cero: entonces el corte es seco,
    /// y eso NO puede dividir entre cero.
    /// </param>
    /// <param name="segundosDeTexto">Lo que se sostiene el texto con la pantalla ya negra.</param>
    public Fundido(Sentido sentido, float segundosDeFundido = FundidoPorOmision,
                   float segundosDeTexto = TextoPorOmision)
    {
        this.sentido = sentido;
        fundido = segundosDeFundido;
        texto = segundosDeTexto;
    }

    /// Cuánto dura la cortinilla entera, en segundos.
    public float Total => fundido + texto;

    /// Opacidad del negro en el instante `t`, entre 0 —transparente— y 1 —negro opaco—.
    ///
    /// Fuera del intervalo se queda en el extremo que corresponde: nunca devuelve algo fuera
    /// de [0, 1] ni retrocede. Un alfa que va y viene se ve como un parpadeo.
    public float Alfa(float t)
    {
        // Los extremos se comprueban antes que la rampa: con fundido cero la rampa no tiene
        // anchura y no puede dividir. En Abriendo, el chequeo de `t` al final va primero para
        // que con corte seco el alfa valga 0 en Total y no 1.
        if (sentido == Sentido.Cerrando)
        {
            if (t >= fundido) return 1f;
            if (t <= 0f) return 0f;
            return t / fundido;
        }

        float u = t - texto;
        if (u >= fundido) return 0f;
        if (u <= 0f) return 1f;
        return 1f - u / fundido;
    }

    /// Si el texto se lee en el instante `t`.
    ///
    /// SOLO SE LEE CON LA PANTALLA COMPLETAMENTE NEGRA, en los dos sentidos. Es el único
    /// invariante que de verdad importa de esta clase: el texto compite con la escena, y si
    /// aparece mientras todavía se ve el claro con la batería, no se lee ninguno de los dos.
    public bool TextoVisible(float t) =>
        sentido == Sentido.Cerrando ? t >= fundido : t < texto;

    /// Si la cortinilla ya cumplió. En `Cerrando` es el momento de salir de la aplicación.
    public bool Termino(float t) => t >= Total;
}
