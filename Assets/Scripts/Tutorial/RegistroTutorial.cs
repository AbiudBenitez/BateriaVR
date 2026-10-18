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
    }

    [System.Serializable]
    public class Volcado
    {
        public bool completado;
        public float segundosTotales;
        public PasoVolcado[] pasos;
    }

    public static Volcado Construir(GuionTutorial.Resultado[] resultados,
                                    float[] segundosPorPaso,
                                    bool completado)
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
            };
        }

        return new Volcado
        {
            completado = completado,
            // El total sale de la suma, no de un reloj aparte que podría discrepar.
            segundosTotales = total,
            pasos = pasos,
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
