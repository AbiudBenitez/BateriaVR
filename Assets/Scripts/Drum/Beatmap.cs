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
    [Tooltip("Cómo se llama esta pista para el jugador. Lo rellena el importador desde el JSON, " +
             "que es donde lo escribe gen_practica.py: el nombre del asset es para el disco y " +
             "este es para leerse.")]
    public string titulo;

    public AudioClip pista;

    [Tooltip("Tempo de la pista. Debe coincidir EXACTAMENTE con el real: un BPM aproximado " +
             "desincroniza a los pocos compases.")]
    public double bpm = 120.0;

    [Min(1), Tooltip("Pulsos por compás: 4 para 4/4, 3 para 3/4.")]
    public int pulsosPorCompas = 4;

    [Header("Notas")]
    [Tooltip("No hace falta que estén ordenadas: se ordenan al cargar.")]
    public Nota[] notas = Array.Empty<Nota>();

    /// Las piezas que esta pista pide, en el orden del kit y sin repetir.
    ///
    /// ES LO QUE PERMITE ARMAR EL KIT POR CANCIÓN. Las cuatro pistas que existen piden dos
    /// piezas —bombo y tarola—, así que cinco de los siete pads están en escena sin que ninguna
    /// pista los pida nunca. Con esto, el kit activo pasa a ser lo que la canción necesita.
    ///
    /// Y ELIMINA UN DEFECTO POR CONSTRUCCIÓN: hoy una nota cuya pieza no tiene pad no tiene
    /// destino al que viajar. Si los pads activos son exactamente las piezas que la pista pide,
    /// ese caso no puede existir.
    ///
    /// EL ORDEN LO DECIDE EL KIT, NO LA CANCIÓN. `DisposicionKit.EnOrdenDelKit` ordena de
    /// izquierda a derecha y se queja con el nombre si una pieza no es del kit: una pista que
    /// nombra algo desconocido es un defecto, y descartarlo en silencio dejaría una nota sin pad.
    public string[] PiezasUsadas()
    {
        var nombres = new System.Collections.Generic.List<string>();
        foreach (var n in notas)
            if (n.pieza != null && !string.IsNullOrEmpty(n.pieza.nombrePieza))
                nombres.Add(n.pieza.nombrePieza);

        return DisposicionKit.EnOrdenDelKit(nombres);
    }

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
