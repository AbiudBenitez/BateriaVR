using UnityEngine;

/// Cuánto mide un texto de TextMeshPro en el mundo: cuerpo, ancho de columna y alto del bloque.
///
/// EXISTE PORQUE EL CUERPO DE LA LETRA Y EL TAMAÑO DEL RECT SE ELEGÍAN POR SEPARADO, y esa es la
/// causa de las dos cosas que se reportaron de la pantalla de información: «muy a la izquierda,
/// no al centro» y «muy pequeño».
///
/// La cuenta que lo explica. En TMP 3D el cuerpo renderizado en metros es `fontSize * 0.1`, así
/// que el panel estaba en 0.10 → letras de 1 cm, vistas a 1.2 m. El rect, en cambio, se había
/// fijado a mano en 1.2 m de ancho con el comentario «salen unos 60 caracteres por línea». A
/// 1 cm de cuerpo caben 240, no 60: ninguna línea de la atribución —la más larga tiene 182
/// caracteres— llegaba nunca al borde, así que nada se ajustaba y el texto, alineado a la
/// izquierda, se quedaba pegado al borde izquierdo del rect. Las líneas normales, de 30 a 50
/// caracteres, ocupaban 15 a 25 cm de un rect de 120: empezaban 60 cm a la izquierda del punto
/// donde mira el jugador, o sea unos 25°.
///
/// Las dos quejas eran entonces la MISMA: el rect estaba calculado para un cuerpo catorce veces
/// mayor que el que se acabó poniendo. Centrar el texto o alinearlo distinto no arregla eso
/// —ya se intentó—; lo que lo arregla es que el ancho salga del cuerpo en vez de escribirse
/// aparte.
///
/// ES C# PLANO A PROPÓSITO. Son cuentas, y las cuentas eran justo lo que estaba mal: se pueden
/// comprobar sin visor, sin escena y sin compilar un APK, que es lo que costaba cada intento.
public static class MedidaDeTexto
{
    /// Metros de cuerpo renderizado por cada unidad de `fontSize`, en TMP 3D.
    ///
    /// NO ES UN GUSTO, ES EL FACTOR DE TMP: un `TextMeshPro` en el mundo escala los glifos por
    /// `fontSize / pointSize * 0.1`, y las métricas del glifo vienen en unidades del pointSize,
    /// así que la em sale en `fontSize * 0.1` metros. El Indicador de pad golpeado está en 0.200
    /// y es el que se validó en el visor: 2 cm de cuerpo.
    public const float EmPorCuerpo = 0.1f;

    /// Ancho medio de un carácter como fracción de la em.
    ///
    /// Es un promedio, no una medida exacta: en Liberation Sans la 'i' avanza 0.22 em y la 'M'
    /// 0.83. Para dimensionar una columna de párrafos el promedio basta —y es lo que se puede
    /// calcular sin cargar el font asset, que no existe fuera del editor—. La consecuencia de
    /// que sea aproximado es que TMP parta una línea un carácter antes o después de lo previsto,
    /// que no se nota; la de no calcularlo era un rect cuatro veces más ancho que el texto.
    public const float AvanceMedio = 0.5f;

    /// Separación entre líneas, en ems. El valor por defecto de TMP.
    public const float Interlinea = 1.2f;

    /// El cuerpo renderizado en metros.
    public static float Em(float cuerpo) => cuerpo * EmPorCuerpo;

    /// Lo que avanza un carácter, en metros.
    public static float Avance(float cuerpo) => Em(cuerpo) * AvanceMedio;

    /// Ancho de una columna que quepa `caracteres` por línea, en metros.
    public static float AnchoDeColumna(float cuerpo, int caracteres)
        => Avance(cuerpo) * Mathf.Max(1, caracteres);

    /// Cuántos caracteres caben en un ancho dado. Es la inversa de `AnchoDeColumna`.
    ///
    /// Sirve para leer en voz alta lo que un rect ya puesto significa: con cuerpo 0.10 y ancho
    /// 1.2 devuelve 240, que es el defecto que se reportó dos veces.
    public static int CaracteresPorLinea(float ancho, float cuerpo)
    {
        float avance = Avance(cuerpo);
        if (avance <= 0f) return 0;

        // LA PIZCA ES PARA LA IDA Y VUELTA. `AnchoDeColumna(0.26, 60)` da 0.78000004 en float y
        // dividirlo otra vez puede dar 59.9999: sin esto, el ancho calculado aquí mismo se leería
        // como 59 caracteres. No cambia ningún caso real -medio carácter no decide nada- y evita
        // una diferencia de uno que solo aparece según el redondeo.
        return Mathf.FloorToInt(ancho / avance + 1e-3f);
    }

    /// El cuerpo y la distancia del Indicador de pad golpeado: lo ÚNICO validado en el visor.
    ///
    /// Está en la escena en 0.200 —2 cm de letra— a (0, 0, 0.55), o sea a 1.64 m de unos ojos a
    /// 1.55 m. Es la referencia porque alguien se puso el visor y lo leyó, no porque el número
    /// parezca razonable.
    public const float CuerpoValidado = 0.20f;
    public const float DistanciaValidada = 1.64f;

    /// Lo que de verdad decide si una letra se lee: su tamaño ANGULAR, en radianes.
    ///
    /// Un cuerpo no significa nada sin la distancia a la que se mira. Confundir las dos cosas es
    /// lo que dejó el panel de información con letras de 1 cm MÁS CERCA que el Indicador, y aun
    /// así «comparadas» con él.
    public static float AnguloValidado => Em(CuerpoValidado) / DistanciaValidada;

    /// El ángulo que ocupa la letra, en radianes. Tangente para ángulos pequeños, que es el caso.
    public static float AnguloDeLaLetra(float cuerpo, float distancia)
        => distancia > 0f ? Em(cuerpo) / distancia : 0f;

    /// Lo más lejos que se puede llevar un texto de este cuerpo sin bajar del ángulo validado.
    ///
    /// ES EL TECHO DE «ALEJARLO PARA QUE QUEPA». Alejar un panel lo hace abarcar menos campo de
    /// visión, y eso resuelve un bloque demasiado alto; pero pasado este punto la letra se ve más
    /// pequeña de lo que alguien ya leyó con el visor puesto, y entonces la respuesta deja de ser
    /// la distancia y pasa a ser PAGINAR.
    public static float DistanciaMaximaLegible(float cuerpo)
        => AnguloValidado > 0f ? Em(cuerpo) / AnguloValidado : 0f;

    /// Alto de un bloque de `renglones` líneas, en metros.
    public static float AltoDeBloque(float cuerpo, int renglones)
        => Em(cuerpo) * Interlinea * Mathf.Max(1, renglones);

    /// Cuántos renglones ocupa un texto en una columna de `caracteresPorLinea`.
    ///
    /// SE SIMULA EL AJUSTE, no se divide el largo entre el ancho. TMP ajusta por palabras y es
    /// voraz: llena cada renglón hasta donde cabe la siguiente palabra entera. Dividir daría de
    /// menos —una línea de 61 caracteres cuyo último término no entra ocupa dos renglones, no
    /// uno coma cero dos— y el alto saldría corto, que es como un bloque centrado se desborda
    /// por abajo.
    ///
    /// Una palabra más larga que la columna se parte, igual que hace TMP: las URLs de las
    /// licencias son un caso real.
    public static int RenglonesQueOcupa(string texto, int caracteresPorLinea)
    {
        if (string.IsNullOrEmpty(texto)) return 0;

        int ancho = Mathf.Max(1, caracteresPorLinea);
        int total = 0;

        // Los saltos que el texto ya trae son cortes duros: la atribución es una lista, y una
        // línea por obra es lo que exige la licencia.
        foreach (string dura in texto.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            total += RenglonesDeUnaLinea(dura, ancho);
        }

        return total;
    }

    static int RenglonesDeUnaLinea(string linea, int ancho)
    {
        // Una línea vacía sigue ocupando su renglón: los huecos entre apartados son parte del
        // alto del bloque.
        if (linea.Trim().Length == 0) return 1;

        int renglones = 1;
        int enCurso = 0;

        foreach (string palabra in linea.Split(' '))
        {
            if (palabra.Length == 0) continue;

            int necesita = enCurso == 0 ? palabra.Length : enCurso + 1 + palabra.Length;
            if (necesita <= ancho) { enCurso = necesita; continue; }

            // No cabe: abre renglón. Y si ni sola cabe, se parte tantas veces como haga falta.
            if (enCurso > 0) renglones++;
            enCurso = palabra.Length;

            while (enCurso > ancho)
            {
                renglones++;
                enCurso -= ancho;
            }
        }

        return renglones;
    }
}
