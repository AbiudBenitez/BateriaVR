using System.Collections.Generic;
using System.Text;

/// Parte una frase en renglones para que se lea de arriba abajo y no de lado a lado.
///
/// EXISTE PORQUE EL RÓTULO SE LEÍA MAL EN EL VISOR. Reportado tras la primera corrida con la
/// copia nueva: «el texto del tutorial es difícil de leer en una sola línea». Y es coherente con
/// lo que el rótulo era antes —tres o cuatro palabras, que en una línea se leen de un golpe— y
/// con lo que es ahora: frases de hasta trece palabras. Una línea de trece palabras en un visor
/// obliga a barrer la cabeza de izquierda a derecha, y mientras la cabeza se mueve el texto se
/// mueve con ella, porque el rótulo mira a la cámara.
///
/// LOS CORTES LOS PONEMOS NOSOTROS, no el ajuste automático de TextMeshPro. Dos razones:
///
///   · El rótulo está en `NoWrap` a propósito, para que nadie tenga que adivinar dónde va a
///     partir TMP según el ancho que tenga el rect en esa escena.
///   · El ajuste automático es voraz: llena cada renglón hasta donde cabe y deja el último con
///     lo que sobre, así que una frase de trece palabras puede acabar en dos renglones llenos y
///     uno con una palabra suelta. Eso se lee peor que tres renglones parejos.
///
/// Por eso aquí se busca el ANCHO MÁS ESTRECHO que todavía quepa en el mismo número de
/// renglones: con ese ancho, el reparto sale parejo sin tener que medir nada de la escena.
public static class Renglones
{
    /// A partir de cuántos caracteres se parte una frase.
    ///
    /// SALE DE LO QUE YA SE VALIDÓ EN EL VISOR, no de un gusto: las consignas más largas del
    /// tutorial —«Toca todas las piezas», «Suave, medio y fuerte»— son de 21 caracteres y se
    /// leyeron bien en una línea. Con 28, esas se quedan como están y las frases explicativas,
    /// que van de 54 a 82 caracteres, se parten.
    ///
    /// ES EL NÚMERO QUE HAY QUE VOLVER A MEDIR con el visor puesto. Si 28 sigue siendo ancho, se
    /// baja aquí y no en cada frase.
    public const int PorRenglon = 28;

    /// Cuántos renglones como máximo.
    ///
    /// Tres, que es lo que se pidió tras verlo en el visor: «ponla en 3 líneas para que esté de
    /// forma vertical en el centro». Más de tres y el bloque de texto empieza a tapar el kit que
    /// la frase está explicando.
    public const int MaximoRenglones = 3;

    /// La frase con saltos de línea puestos. Devuelve la misma cadena si ya cabe en un renglón.
    ///
    /// CUÁNTOS RENGLONES SALEN LO DECIDE EL LARGO, no una cuenta fija. Una frase de 82
    /// caracteres va a tres y una de 31 a dos, porque forzar tres en la corta deja renglones de
    /// una palabra —«Bueno,» a solas— y eso se lee peor que dos parejos. Lo que nunca sale es
    /// una línea larga, que es lo que se reportó.
    ///
    /// Los saltos que la frase ya traiga se respetan como cortes duros: el rótulo compone
    /// `$"{n} de 4\n{frase}"`, así que una frase con salto es el caso normal y no el raro, y la
    /// primera línea —«4 de 4»— no se debe mezclar con la segunda.
    public static string Partir(string frase, int maximoRenglones = MaximoRenglones)
    {
        if (string.IsNullOrEmpty(frase)) return frase;
        if (maximoRenglones < 2) return frase;

        var salida = new StringBuilder(frase.Length + 8);
        string[] duros = frase.Replace("\r\n", "\n").Split('\n');

        for (int i = 0; i < duros.Length; i++)
        {
            if (i > 0) salida.Append('\n');
            salida.Append(Parejo(duros[i], maximoRenglones));
        }

        return salida.ToString();
    }

    /// Un trozo sin saltos, repartido en renglones parejos.
    static string Parejo(string trozo, int maximoRenglones)
    {
        List<string> palabras = Palabras(trozo);
        if (palabras.Count <= 1) return trozo.Trim();

        int largoTotal = trozo.Trim().Length;
        if (largoTotal <= PorRenglon) return string.Join(" ", palabras.ToArray());

        // CUÁNTOS RENGLONES. El largo manda, con el máximo como techo: una frase de 31
        // caracteres en tres renglones deja uno con una sola palabra.
        int cuantos = (largoTotal + PorRenglon - 1) / PorRenglon;
        if (cuantos > maximoRenglones) cuantos = maximoRenglones;
        if (cuantos < 2) cuantos = 2;

        // EL ANCHO MÁS ESTRECHO QUE SIGA CABIENDO EN `cuantos` RENGLONES. Un reparto voraz con un
        // ancho holgado llena los primeros y deja el último con lo que sobre; estrechando hasta
        // el límite, los renglones salen parejos sin cambiar cuántos son. Puede quedar algo por
        // encima de `PorRenglon`: entre un renglón de 30 y un cuarto renglón, gana el de 30.
        int minimo = 0;
        foreach (string p in palabras)
            if (p.Length > minimo) minimo = p.Length;

        int bajo = minimo;
        int alto = largoTotal;
        while (bajo < alto)
        {
            int medio = (bajo + alto) / 2;
            if (Cuantos(palabras, medio) <= cuantos) alto = medio;
            else bajo = medio + 1;
        }

        return Repartir(palabras, bajo);
    }

    /// Cuántos renglones hace el reparto voraz con ese ancho.
    static int Cuantos(List<string> palabras, int ancho)
    {
        int renglones = 1;
        int largo = 0;

        foreach (string p in palabras)
        {
            if (largo == 0) { largo = p.Length; continue; }

            // Una palabra más larga que el ancho no se corta: se queda sola y se desborda. Es
            // mejor que partir «distintas:» por la mitad.
            if (largo + 1 + p.Length <= ancho) largo += 1 + p.Length;
            else { renglones++; largo = p.Length; }
        }

        return renglones;
    }

    static string Repartir(List<string> palabras, int ancho)
    {
        var sb = new StringBuilder();
        int largo = 0;

        foreach (string p in palabras)
        {
            if (largo == 0) { sb.Append(p); largo = p.Length; continue; }

            if (largo + 1 + p.Length <= ancho)
            {
                sb.Append(' ').Append(p);
                largo += 1 + p.Length;
            }
            else
            {
                sb.Append('\n').Append(p);
                largo = p.Length;
            }
        }

        return sb.ToString();
    }

    /// Las palabras del trozo, sin vacíos. Separa por cualquier espacio en blanco.
    static List<string> Palabras(string trozo)
    {
        var palabras = new List<string>();
        int desde = -1;

        for (int i = 0; i < trozo.Length; i++)
        {
            bool blanco = char.IsWhiteSpace(trozo[i]);
            if (!blanco && desde < 0) desde = i;
            else if (blanco && desde >= 0) { palabras.Add(trozo.Substring(desde, i - desde)); desde = -1; }
        }
        if (desde >= 0) palabras.Add(trozo.Substring(desde));

        return palabras;
    }
}
