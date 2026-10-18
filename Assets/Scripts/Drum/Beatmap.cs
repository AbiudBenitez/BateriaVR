using System;
using UnityEngine;

/// Las notas de una pista, colocadas en beats.
///
/// Es un ScriptableObject y no un formato de texto por una razón de equipo, no técnica: el área
/// de música no va a autorizar beatmaps por su cuenta en la ventana que queda, así que la
/// autonomía que compraría un parser no se usaría y su coste sí se pagaría. Queda anotado
/// como lo que habría que revisar si el proyecto continuara.
[CreateAssetMenu(fileName = "Beatmap", menuName = "Batería/Beatmap")]
public sealed class Beatmap : ScriptableObject
{
    [Serializable]
    public struct Nota
    {
        [Tooltip("Posición en beats desde el inicio de la canción. 0 es el primer pulso.")]
        public double beat;

        [Tooltip("Pieza que hay que golpear. Debe ser una de las del kit.")]
        public DrumKitPiece pieza;
    }

    [Header("Pista")]
    public AudioClip pista;

    [Tooltip("Tempo de la pista. Debe coincidir EXACTAMENTE con el real: un BPM aproximado " +
             "desincroniza a los pocos compases.")]
    public double bpm = 120.0;

    [Min(1), Tooltip("Pulsos por compás: 4 para 4/4, 3 para 3/4.")]
    public int pulsosPorCompas = 4;

    [Header("Notas")]
    [Tooltip("No hace falta que estén ordenadas: se ordenan al cargar.")]
    public Nota[] notas = Array.Empty<Nota>();

    /// Devuelve las notas ordenadas por beat, sin tocar el asset.
    ///
    /// Se ordena en lugar de exigirlo al autor: colocar notas en el inspector es ya bastante
    /// trabajo, y un beatmap que falla silenciosamente por estar desordenado sería un defecto
    /// imposible de ver.
    public Nota[] NotasOrdenadas()
    {
        var copia = (Nota[])notas.Clone();
        Array.Sort(copia, (a, b) => a.beat.CompareTo(b.beat));
        return copia;
    }
}
