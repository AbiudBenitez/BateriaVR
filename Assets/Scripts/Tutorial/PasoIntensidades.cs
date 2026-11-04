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

    /// Si ese nivel ya se consiguio en este intento.
    public bool Logrado(int nivel) => logrados.Contains(nivel);

    /// Los tres niveles con una marca en los conseguidos: «suave ✓ · medio ✓ · fuerte —».
    ///
    /// VIVE AQUI Y NO EN EL CONDUCTOR porque el orden -suave, medio, fuerte- es del paso: es el
    /// eje que el paso ensena, el mismo que usa SiguienteQueFalta para decidir que demostrar. Si
    /// el rotulo lo pintara en otro orden, el usuario veria una lista y la demostracion
    /// insistiria en otra. Y aqui se puede probar sin montar una escena.
    ///
    /// ESTE TEXTO ES LA MITAD DEL PASO. «Puedes golpear con tres fuerzas distintas» es una
    /// afirmacion hasta que el usuario ve cual acaba de conseguir: sin la marca, quien golpea
    /// tres veces fuerte no tiene forma de saber por que el paso no avanza.
    public string Marcador()
    {
        return $"suave {Marca(HitIntensity.Suave)} · "
             + $"medio {Marca(HitIntensity.Medio)} · "
             + $"fuerte {Marca(HitIntensity.Fuerte)}";
    }

    string Marca(int nivel) => logrados.Contains(nivel) ? "✓" : "—";

    public override void Registrar(in GolpeTutorial golpe)
    {
        if (System.Array.IndexOf(Niveles, golpe.Intensidad) >= 0)
            logrados.Add(golpe.Intensidad);
    }

    public override void Reiniciar() => logrados.Clear();
}
