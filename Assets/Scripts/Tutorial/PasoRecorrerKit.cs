using System.Collections.Generic;
using System.Linq;

/// IT.1b — dónde está cada pieza del kit.
///
/// Acepta cualquier orden. Imponer uno obligaría al usuario a recordar una secuencia, que es
/// memoria y no comprensión espacial: lo que el paso enseña es dónde están las piezas.
public sealed class PasoRecorrerKit : PasoTutorial
{
    readonly string[] piezas;
    readonly HashSet<string> tocadas = new HashSet<string>();

    public PasoRecorrerKit(string[] piezasDelKit)
    {
        piezas = piezasDelKit ?? new string[0];
    }

    public override string Id => "IT.1b";
    public override bool Completo => tocadas.Count >= piezas.Length && piezas.Length > 0;

    /// Cuántas piezas quedan. La demostración lo usa para insistir solo en esas.
    public int Faltan => piezas.Length - tocadas.Count;

    /// Las piezas que aún no se han tocado, en el orden del kit.
    public string[] Pendientes => piezas.Where(p => !tocadas.Contains(p)).ToArray();

    public override int Progreso => tocadas.Count;

    public override void Registrar(in GolpeTutorial golpe)
    {
        // Una pieza que no es del kit se ignora en silencio: no completa ni descompleta.
        // Puede venir de un pad de prueba o de un kit distinto, y en ninguno de los dos casos
        // significa que el usuario haya aprendido o desaprendido algo.
        if (System.Array.IndexOf(piezas, golpe.Pieza) >= 0)
            tocadas.Add(golpe.Pieza);
    }

    public override void Reiniciar() => tocadas.Clear();
}
