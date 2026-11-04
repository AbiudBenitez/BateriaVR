using System.IO;
using UnityEngine;

/// Vuelca lo que costó el tutorial. ES LA EVIDENCIA DE LA MEDIDA DE ÉXITO 6.
///
/// La carta sponsor pide que un usuario sin experiencia previa comprenda el uso sin
/// instrucción escrita. Si la mayoría de los participantes pasa cada paso a la primera, eso lo
/// demuestra; si un paso concreto cuesta tres intentos a todo el mundo, señala exactamente qué
/// no se entiende. Sin este archivo, la medida 6 se cerraría con una opinión.
public static class RegistroTutorial
{
    [System.Serializable]
    public struct PasoVolcado
    {
        public string id;
        public int intentos;
        public float segundos;
        public bool logrado;

        /// Cuánto tardó el usuario en hacer ALGO desde que la demostración terminó.
        ///
        /// ES LA MÉTRICA DE COMPRENSIÓN DE VERDAD, y la razón es que "intentos" no lo es.
        /// Intentos está acotado en tres y cuantizado: en las nueve corridas medidas vale 1 en
        /// tres pasos y 3 en el cuarto, o sea varianza cero, y una variable sin varianza no
        /// puede distinguir a quien entendió de quien no. Peor: el paso del pulso marcaba tres
        /// intentos y no logrado en las nueve, lo cual NO significa que nadie entendiera "sigue
        /// el pulso" — lo entendían y fallaban por ochenta milisegundos. Comprensión y
        /// precisión motriz son diagnósticos opuestos y aquel número los confundía.
        ///
        /// Este no: medio segundo es que entendió, seis segundos es que no. Y no se mueve al
        /// cambiar el plazo de intento, que es la otra cosa que invalidaba al anterior.
        /// Negativo significa que no golpeó en todo el paso.
        public float segundosHastaPrimerGolpe;
    }

    /// Un golpe tal como ocurrió. EL ARCHIVO LLEVA LOS DATOS CRUDOS.
    ///
    /// Es la misma regla que SessionStats ya aplica: un informe que solo lleva promedios no se
    /// puede reanalizar. Con nueve corridas y solo el resumen no se podía responder POR QUÉ
    /// fallaba un paso, únicamente SI fallaba, y la diferencia costó una sesión entera.
    [System.Serializable]
    public struct GolpeVolcado
    {
        public string paso;
        public int intento;
        public string pieza;
        public int intensidad;
        public string veredicto;

        /// Milisegundos respecto al instante en que se le esperaba. Negativo es adelantado.
        /// Vale cero en los pasos que no juzgan el tiempo.
        public float desfaseMs;

        /// Segundos desde que terminó la demostración del paso. Sitúa el golpe en el paso y
        /// permite saber si golpeó mientras la baqueta aún demostraba.
        public float segundoDelPaso;
    }

    /// Qué copia del tutorial se jugó.
    ///
    /// SIN ESTO LA MEDIDA 6 NO SE PUEDE DEFENDER DESPUES. El tutorial paso de ensenar con una
    /// consigna de tres palabras a explicar cada paso con una frase antes de demostrarlo, y el
    /// criterio escrito de antemano es: si el tiempo hasta el primer golpe sube respecto de las
    /// corridas del 18 al 20 de octubre, la copia larga de ese paso se revierte.
    ///
    /// Esa comparacion se hace sobre archivos de la misma carpeta. Sin un campo que diga cual es
    /// cual, las corridas nuevas y las viejas se mezclan y no hay forma de separarlas despues:
    /// los JSON no llevan nada mas que el reloj del sistema, y el reloj del visor se ha
    /// reiniciado mas de una vez.
    ///
    /// Las corridas SIN este campo son la copia corta, la de octubre.
    public const string CopiaActual = "presentacion-larga";

    [System.Serializable]
    public class Volcado
    {
        /// Ver CopiaActual. Un volcado sin esto es de antes de que existiera.
        public string copia;

        public bool completado;
        public float segundosTotales;
        public PasoVolcado[] pasos;
        public GolpeVolcado[] golpes;
    }

    public static Volcado Construir(GuionTutorial.Resultado[] resultados,
                                    float[] segundosPorPaso,
                                    bool completado,
                                    float[] segundosHastaPrimerGolpe = null,
                                    GolpeVolcado[] golpes = null)
    {
        if (resultados == null) resultados = new GuionTutorial.Resultado[0];

        var pasos = new PasoVolcado[resultados.Length];
        float total = 0f;

        for (int i = 0; i < resultados.Length; i++)
        {
            // Un tiempo que falta vale cero en vez de reventar: el registro no puede perderse
            // entero porque falte un dato secundario.
            float s = (segundosPorPaso != null && i < segundosPorPaso.Length)
                      ? segundosPorPaso[i] : 0f;
            total += s;

            pasos[i] = new PasoVolcado
            {
                id = resultados[i].Id,
                intentos = resultados[i].Intentos,
                segundos = s,
                logrado = resultados[i].Logrado,
                // Negativo: no golpeó en todo el paso. Cero sería indistinguible de golpear
                // en el instante exacto, que es un dato real y distinto.
                segundosHastaPrimerGolpe =
                    (segundosHastaPrimerGolpe != null && i < segundosHastaPrimerGolpe.Length)
                    ? segundosHastaPrimerGolpe[i] : -1f,
            };
        }

        return new Volcado
        {
            copia = CopiaActual,
            completado = completado,
            // El total sale de la suma, no de un reloj aparte que podría discrepar.
            segundosTotales = total,
            pasos = pasos,
            golpes = golpes ?? new GolpeVolcado[0],
        };
    }

    /// Escribe el volcado y devuelve la ruta. Devuelve null si no se pudo escribir.
    public static string Escribir(Volcado v)
    {
        try
        {
            string ruta = Path.Combine(Application.persistentDataPath,
                $"tutorial_{System.DateTime.Now:yyyyMMdd_HHmmss}.json");
            File.WriteAllText(ruta, JsonUtility.ToJson(v, true));
            return ruta;
        }
        catch (IOException e)
        {
            Debug.LogError($"[RegistroTutorial] No pude escribir el registro: {e.Message}");
            return null;
        }
    }
}
