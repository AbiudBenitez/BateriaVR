using System.Collections.Generic;

/// Cuánto tardó el usuario en golpear por primera vez en cada paso, desde que acabó la
/// demostración.
///
/// ES EL NÚMERO DE LA MEDIDA DE ÉXITO 6, y el único que empeora si el texto estorba en vez de
/// ayudar. El criterio está escrito de antemano: si sube respecto de las corridas del 18 al 20 de
/// octubre, la copia larga de ese paso se revierte. Por eso vive aquí, en C# plano y con pruebas,
/// y no como tres variables sueltas dentro del conductor: ahí llevaba tres defectos a la vez y
/// ninguno se veía, porque un -1 se lee como «no golpeó» y eso es un dato plausible.
///
/// LOS TRES DEFECTOS QUE CORRIGE, medidos sobre seis corridas reales:
///
///   1. EL PASO DEL PULSO DABA -1 EN LAS SEIS. El origen se fijaba al terminar la corrutina de
///      demostración, y en ese paso el metrónomo no se calla durante el turno del usuario -es la
///      decisión que hizo funcionar el paso-, así que la corrutina no volvía hasta que el turno
///      había acabado. Los 34 golpes del usuario llegaban con el origen todavía sin fijar.
///
///   2. UN GOLPE DURANTE LA DEMOSTRACIÓN DEJABA EL -1 PEGADO. El conductor encendía su bandera
///      «ya golpeó» con el primer golpe, válido o no, así que al impaciente que golpea mientras
///      la baqueta fantasma baja no se le medía nunca el primer golpe de verdad. Pasó en tres de
///      las seis corridas, siempre en el paso de las intensidades.
///
///   3. CON REINTENTOS, LA LISTA SE DESALINEABA. Se guardaba AÑADIENDO al final y la bandera se
///      reiniciaba en cada intento, así que un paso con tres intentos podía dejar tres entradas
///      donde había un paso: a partir de ahí, el tiempo de un paso quedaba atribuido al
///      siguiente. Es el mismo defecto que ya costó corregir en la lista de segundos por paso.
///      Aquí se guarda POR ÍNDICE DE PASO, así que un reintento no puede añadir nada.
public sealed class PrimerGolpe
{
    /// No hubo golpe después de la demostración. NO es cero: cero sería golpear en el instante
    /// exacto, que es un dato real y distinto.
    public const float NoHubo = -1f;

    readonly List<float> porPaso = new List<float>();

    /// Anota un golpe del paso `paso`.
    ///
    /// Se queda el PRIMERO VÁLIDO de cada paso y descarta el resto. Un valor negativo es un golpe
    /// sin origen -llegó durante la demostración, o antes de que hubiera demostración- y no
    /// cuenta: no es que tardara menos de cero, es que la pregunta no aplica.
    public void Anotar(int paso, float segundosDesdeLaDemostracion)
    {
        if (paso < 0) return;
        if (segundosDesdeLaDemostracion < 0f) return;

        Reservar(paso + 1);
        if (porPaso[paso] < 0f) porPaso[paso] = segundosDesdeLaDemostracion;
    }

    /// Deja sitio para `pasos` pasos, rellenando con `NoHubo` lo que falte.
    ///
    /// Lo llama el conductor al cerrar cada paso, para que la lista tenga una entrada por paso
    /// aunque en ese paso no se golpease: una lista más corta que la de resultados es cómo se
    /// desalinean las dos.
    public void CerrarHasta(int pasos) => Reservar(pasos);

    /// Lo anotado para ese paso, o `NoHubo`.
    public float De(int paso)
        => paso >= 0 && paso < porPaso.Count ? porPaso[paso] : NoHubo;

    public int Pasos => porPaso.Count;

    public float[] Valores() => porPaso.ToArray();

    public void Reiniciar() => porPaso.Clear();

    void Reservar(int cuantos)
    {
        while (porPaso.Count < cuantos) porPaso.Add(NoHubo);
    }
}
