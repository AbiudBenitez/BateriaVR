using System.Collections.Generic;

/// IT.3 — que la fuerza del golpe cambia el sonido.
///
/// Exige los tres niveles. Golpear fuerte veinte veces no demuestra control de intensidad:
/// demuestra que se puede golpear fuerte. El paso enseña el EJE, y un eje no se recorre
/// quedándose en un extremo.
///
/// La clasificación la hace HitIntensity.From, la misma que durante el juego. Si el tutorial
/// usara su propio umbral, alguien podría aprobar aquí y luego no conseguir un golpe fuerte
/// jugando.
public sealed class PasoIntensidades : PasoTutorial
{
    static readonly int[] Niveles =
        { HitIntensity.Suave, HitIntensity.Medio, HitIntensity.Fuerte };

    readonly HashSet<int> logrados = new HashSet<int>();

    public override string Id => "IT.3";
    public override bool Completo => logrados.Count >= Niveles.Length;

    /// El nivel que falta, en orden de suave a fuerte. Devuelve 0 si no falta ninguno.
    public int SiguienteQueFalta
    {
        get
        {
            foreach (var n in Niveles)
                if (!logrados.Contains(n)) return n;
            return 0;
        }
    }

    public override int Progreso => logrados.Count;

    public override void Registrar(in GolpeTutorial golpe)
    {
        if (System.Array.IndexOf(Niveles, golpe.Intensidad) >= 0)
            logrados.Add(golpe.Intensidad);
    }

    public override void Reiniciar() => logrados.Clear();
}
