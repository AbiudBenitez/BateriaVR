using System.Collections.Generic;
using UnityEngine;

/// Deja en el kit solo las piezas que la canción pide, y las recoloca para usar el sitio que
/// sobra.
///
/// EL DATO QUE JUSTIFICA ESTO. Las cuatro pistas de práctica que existen piden DOS piezas —bombo
/// y tarola—: 64 notas la primera, 160 las otras tres, y ni una sola para las otras cinco. Cinco
/// de los siete pads están en escena sin que ninguna pista los pida nunca, y encima estiran el
/// kit a lo ancho y a lo alto para dejarles sitio.
///
/// LO QUE SE GANA NO ES ESPACIO, ES CAMPO DE VISIÓN. Con cuatro piezas o menos el kit entero
/// cabe en una fila, a un radio y una altura, con CERO recorrido vertical. El propio comentario
/// de `ConstruirKit` identifica el recorrido vertical como el problema real: «la disposición
/// anterior abarcaba 43 grados de elevación: con la mirada en la tarola, el crash quedaba 37
/// grados por encima y en la práctica no se veía».
///
/// Y ELIMINA UN DEFECTO POR CONSTRUCCIÓN: una nota cuya pieza no tiene pad no tiene destino al
/// que viajar. Si los pads activos son exactamente las piezas que la pista pide, ese caso no
/// puede existir.
///
/// LA TABLA NO ESTÁ AQUÍ. Está en `DisposicionKit`, que es la misma que usa `ConstruirKit` para
/// montar la escena: dos copias de las mismas coordenadas se desincronizan, y aquí eso saldría
/// como pads que se mueven a sitios distintos de los que la escena tiene guardados.
public sealed class KitPorCancion : MonoBehaviour
{
    [SerializeField, Tooltip("Los pads del kit. SE LLAMA 'pads' A PROPÓSITO: el barrido de " +
                             "ConstruirKit rellena todo campo DrumPad[] con ese nombre, así que " +
                             "este consumidor se cablea solo al reconstruir el kit. Una lista a " +
                             "mano se olvida del octavo consumidor.")]
    DrumPad[] pads;

    /// Qué piezas quedaron activas la última vez. Para poder comprobarlo sin mirar la escena.
    readonly List<string> activas = new List<string>();

    public IList<string> Activas => activas;

    void Awake()
    {
        if (pads == null || pads.Length == 0)
            Debug.LogError($"[KitPorCancion] '{name}' no tiene pads: el kit no se podría " +
                           "recolocar y la canción saldría con las siete piezas puestas.", this);
    }

    /// Enciende las piezas que la pista pide y apaga las demás.
    ///
    /// SI LA PISTA NO PIDE NADA, EL KIT SE QUEDA COMPLETO. Una lista vacía es un beatmap sin
    /// notas o un error de lectura, y apagar las siete piezas dejaría al jugador delante de un
    /// claro sin batería preguntándose qué rompió.
    public void Aplicar(IList<string> piezas)
    {
        if (pads == null) return;

        if (piezas == null || piezas.Count == 0)
        {
            Traza.Anota("[KitPorCancion] la pista no pide piezas; dejo el kit completo");
            Completo();
            return;
        }

        var puestos = DisposicionKit.Para(piezas);
        activas.Clear();

        foreach (var pad in pads)
        {
            if (pad == null) continue;

            int cual = Indice(puestos, pad.NombrePieza);
            bool usada = cual >= 0;

            pad.gameObject.SetActive(usada);
            if (!usada) continue;

            // LA POSICIÓN ES LA MISMA CUENTA QUE HACE ConstruirKit, porque es la suya:
            // DisposicionKit.Centro. Si aquí se hiciera otra trigonometría, las pruebas que
            // comprueban que ningún par de pads se solapa pasarían mientras la escena los
            // colocaría en otro sitio.
            //
            // LOCAL Y NO MUNDO, al contrario que ConstruirKit. Aquel fuerza la raíz del kit al
            // origen antes de colocar, así que allí las dos coinciden. Aquí no: el PadCalibrator
            // mueve la RAÍZ con el botón A para ajustar el kit a la altura del jugador, y usar
            // la posición de mundo tiraría esa calibración al empezar cada canción.
            pad.transform.localPosition = DisposicionKit.Centro(puestos[cual]);
            activas.Add(pad.NombrePieza);
        }

        Traza.Anota($"kit por cancion: {activas.Count} piezas ({string.Join(", ", activas.ToArray())})");
    }

    /// Devuelve el kit a las siete piezas y a sus sitios de siempre.
    ///
    /// LO NECESITAN EL TUTORIAL Y EL MODO LIBRE: el tutorial tiene un paso que pide recorrer el
    /// kit entero, y el modo libre es «la batería entera». Sin esto, entrar en cualquiera de los
    /// dos después de una canción dejaría dos pads en el sitio de la canción y cinco apagados.
    public void Completo()
    {
        if (pads == null) return;

        var puestos = DisposicionKit.Completa();
        activas.Clear();

        foreach (var pad in pads)
        {
            if (pad == null) continue;

            pad.gameObject.SetActive(true);

            int cual = Indice(puestos, pad.NombrePieza);
            if (cual >= 0) pad.transform.localPosition = DisposicionKit.Centro(puestos[cual]);
            activas.Add(pad.NombrePieza);
        }
    }

    static int Indice(DisposicionKit.Puesto[] puestos, string pieza)
    {
        for (int i = 0; i < puestos.Length; i++)
            if (puestos[i].Pieza == pieza) return i;
        return -1;
    }
}
