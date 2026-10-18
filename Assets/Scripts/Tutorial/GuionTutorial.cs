using System.Collections.Generic;

/// Conduce la secuencia de pasos y cuenta los intentos.
///
/// No sabe de pads, de audio ni de escena: recibe golpes ya traducidos y avisos de que venció
/// el plazo. Por eso se prueba entero sin montar nada.
public sealed class GuionTutorial
{
    /// Lo que costó un paso. Es la evidencia de la medida de éxito 6.
    public struct Resultado
    {
        public string Id;
        public int Intentos;
        public bool Logrado;
    }

    readonly PasoTutorial[] pasos;
    readonly int intentosMaximos;
    readonly List<Resultado> resultados = new List<Resultado>();

    int indice;
    int intento = 1;

    public GuionTutorial(PasoTutorial[] pasos, int intentosMaximos = 3)
    {
        this.pasos = pasos ?? new PasoTutorial[0];
        this.intentosMaximos = intentosMaximos < 1 ? 1 : intentosMaximos;
    }

    public PasoTutorial PasoActual => Terminado ? null : pasos[indice];
    public bool Terminado => indice >= pasos.Length;

    /// Qué intento del paso actual se está jugando, empezando en 1.
    public int IntentoActual => intento;

    public Resultado[] Resultados => resultados.ToArray();

    /// Se dispara al cambiar de paso o al terminar. El conductor lo usa para demostrar.
    public event System.Action<PasoTutorial> PasoCambiado;

    public void Registrar(in GolpeTutorial golpe)
    {
        if (Terminado) return;

        pasos[indice].Registrar(golpe);

        // Golpear mal NO gasta intentos: solo el reloj los gasta.
        if (pasos[indice].Completo) Cerrar(logrado: true);
    }

    /// Venció el plazo del intento sin que el paso se completara.
    public void VencioElPlazo()
    {
        if (Terminado) return;

        if (intento >= intentosMaximos)
        {
            Cerrar(logrado: false);
            return;
        }

        intento++;
        // Reiniciar es imprescindible: sin ello, el progreso a medias del intento anterior
        // contaría para el siguiente y el conteo dejaría de medir nada.
        pasos[indice].Reiniciar();
        PasoCambiado?.Invoke(pasos[indice]);
    }

    void Cerrar(bool logrado)
    {
        resultados.Add(new Resultado
        {
            Id = pasos[indice].Id,
            Intentos = intento,
            Logrado = logrado,
        });

        indice++;
        intento = 1;
        if (!Terminado) pasos[indice].Reiniciar();
        PasoCambiado?.Invoke(Terminado ? null : pasos[indice]);
    }
}
