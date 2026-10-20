using System.IO;
using System.Text;
using UnityEngine;

/// Deja constancia en un ARCHIVO de por dónde va la aplicación.
///
/// POR QUÉ NO BASTA Debug.Log. En una build de release Unity no lo reenvía a logcat, y en una
/// de diagnóstico sí —pero adb logcat ha fallado o devuelto vacío la mayor parte de esta
/// sesión: el visor se duerme, pierde el modo inalámbrico, o el búfer circular se reescribe
/// antes de poder leerlo.
///
/// Un archivo en persistentDataPath sobrevive a todo eso y se recoge con el mismo
/// `quest.sh pull` que ya trae las métricas, que es la vía que nunca ha fallado.
///
/// Vive en el ensamblado Drum, que es el que todos los demás referencian. Ponerla en Flujo la
/// dejaba invisible para Tutorial, porque Flujo ya depende de Tutorial y la referencia inversa
/// sería circular.
///
/// Se escribe de golpe al pausar o salir, no línea a línea: abrir y cerrar un archivo en cada
/// evento costaría fotogramas, y los fotogramas son latencia.
public static class Traza
{
    const int Capacidad = 400;

    static readonly string[] lineas = new string[Capacidad];
    static int cuantas;
    static float inicio = -1f;

    /// Anota un evento. Lleva el instante para poder reconstruir el orden y las esperas.
    public static void Anota(string texto)
    {
        if (inicio < 0f) inicio = Time.unscaledTime;

        if (cuantas < Capacidad)
            lineas[cuantas++] = $"{Time.unscaledTime - inicio,7:F2}  {texto}";

        // También al log, por si esta vez sí se puede leer.
        Debug.Log($"[Traza] {texto}");
    }

    /// Escribe lo anotado. Devuelve la ruta, o null si no se pudo.
    public static string Volcar()
    {
        if (cuantas == 0) return null;

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine($"traza {System.DateTime.Now:s}");
            sb.AppendLine($"{cuantas} eventos" + (cuantas >= Capacidad ? " (se lleno)" : ""));
            sb.AppendLine();
            for (int i = 0; i < cuantas; i++) sb.AppendLine(lineas[i]);

            string ruta = Path.Combine(Application.persistentDataPath,
                $"traza_{System.DateTime.Now:yyyyMMdd_HHmmss}.txt");
            File.WriteAllText(ruta, sb.ToString());
            return ruta;
        }
        catch (IOException e)
        {
            Debug.LogError($"[Traza] No pude escribir: {e.Message}");
            return null;
        }
    }
}
