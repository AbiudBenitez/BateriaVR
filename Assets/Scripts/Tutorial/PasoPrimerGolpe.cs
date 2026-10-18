/// IT.1a — que la punta de la baqueta es lo que registra el golpe.
///
/// Cualquier golpe lo cumple, incluido uno flojo o fuera de tiempo. El paso no enseña a
/// acertar: enseña que golpear con la punta produce un efecto. Exigir precisión aquí mediría
/// algo que todavía no se ha explicado.
public sealed class PasoPrimerGolpe : PasoTutorial
{
    bool golpeado;

    public override string Id => "IT.1a";
    public override bool Completo => golpeado;
    public override void Registrar(in GolpeTutorial golpe) => golpeado = true;
    public override void Reiniciar() => golpeado = false;
}
