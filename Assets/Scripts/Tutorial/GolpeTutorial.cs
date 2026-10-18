/// Lo que un paso del tutorial necesita saber de un golpe.
///
/// NO es un DrumHit. Un DrumHit arrastra DrumPad, Vector3 y XRNode, que obligarían a montar
/// una escena para probar una regla que es aritmética sobre tres valores. TutorialRunner hace
/// la traducción en el único sitio donde sí hay escena.
public readonly struct GolpeTutorial
{
    public readonly string Pieza;
    public readonly int Intensidad;             // HitIntensity.Suave / Medio / Fuerte
    public readonly HitJudge.Veredicto Veredicto;

    public GolpeTutorial(string pieza, int intensidad, HitJudge.Veredicto veredicto)
    {
        Pieza = pieza;
        Intensidad = intensidad;
        Veredicto = veredicto;
    }
}
