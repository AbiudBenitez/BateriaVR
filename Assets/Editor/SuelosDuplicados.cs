using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Apaga los suelos que ya hubiera en la escena antes de poner el del entorno.
///
/// Dos superficies planas a la misma altura producen z-fighting: el GPU no puede decidir cuál
/// está delante y alterna por píxel, lo que se ve como un cuadro parpadeando. Las escenas de
/// los capítulos traen su propio `Floor`, así que al añadir el suelo del entorno había dos.
///
/// SE APAGAN, NO SE BORRAN. Esos suelos pueden ser parte del montaje del rig, y un objeto
/// borrado no se puede devolver si resulta que hacía falta.
public static class SuelosDuplicados
{
    /// Un suelo es un objeto con malla visible, prácticamente sin altura, cerca de y=0.
    ///
    /// Se identifica por su FORMA y no por su nombre: alguien puede llamarlo "Floor", "Piso",
    /// "Base" o "GameObject (3)", y el z-fighting ocurre igual.
    public static List<GameObject> Apagar(Transform excluir)
    {
        var apagados = new List<GameObject>();

        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (excluir != null && r.transform.IsChildOf(excluir)) continue;

            var b = r.bounds;
            bool plano = b.size.y < 0.05f;
            bool aNivel = Mathf.Abs(b.center.y) < 0.05f;
            bool ancho = b.size.x > 2f && b.size.z > 2f;   // no es una moneda en el suelo

            if (plano && aNivel && ancho)
            {
                r.enabled = false;
                apagados.Add(r.gameObject);
            }
        }
        return apagados;
    }
}
