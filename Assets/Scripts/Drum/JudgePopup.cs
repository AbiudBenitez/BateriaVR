using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// Muestra el veredicto sobre el pad que se acaba de golpear.
///
/// Existe porque un marcador colocado arriba obliga a dejar de ver los pads para leerlo, y en
/// VR eso significa dejar de ver lo que estás tocando. La respuesta a un golpe tiene que
/// aparecer DONDE YA ESTÁS MIRANDO; el total acumulado puede esperar a que levantes la vista.
///
/// El marcador llama a Mostrar() desde el camino del golpe, así que aquí no se instancia ni se
/// formatea nada: los textos se reservan en Awake y solo se encienden.
public sealed class JudgePopup : MonoBehaviour
{
    [SerializeField, Tooltip("Altura sobre el pad a la que aparece el veredicto.")]
    float alturaSobrePad = 0.18f;

    [SerializeField, Tooltip("Cuánto sube mientras se desvanece, en metros.")]
    float subida = 0.12f;

    [SerializeField, Tooltip("Segundos que dura visible. Más de medio segundo se encima con " +
                             "el siguiente golpe en un patrón rápido.")]
    float duracion = 0.45f;

    [SerializeField, Tooltip("Tamaño de la letra, EN METROS: es texto 3D, no de pantalla. " +
                             "0.05 resultó grande, 0.032 seguía pesando. A 0.016 el veredicto " +
                             "se lee de reojo sin reclamar atención: importa, pero el jugador " +
                             "no debe estar pendiente del marcador mientras toca.")]
    float tamano = 0.00556f;

    [SerializeField, Min(2), Tooltip("Veredictos visibles a la vez. Se reservan en Awake: " +
                                     "instanciar en el camino del golpe costaría frames.")]
    int capacidad = 8;

    [Header("Colores")]
    [SerializeField] Color colorPerfect = new Color(0.40f, 0.85f, 0.55f);
    [SerializeField] Color colorGood    = new Color(0.96f, 0.70f, 0.51f);
    [SerializeField] Color colorMiss    = new Color(0.90f, 0.45f, 0.45f);

    struct Globo
    {
        public TMP_Text texto;
        public Transform tr;
        public float nacio;
        public Vector3 origen;
        public bool activo;
    }

    Globo[] globos;
    int siguiente;
    Transform camara;

    void Awake()
    {
        camara = Camera.main != null ? Camera.main.transform : null;

        globos = new Globo[capacidad];
        for (int i = 0; i < capacidad; i++)
        {
            var go = new GameObject($"Veredicto{i:00}");
            go.transform.SetParent(transform, false);
            var t = go.AddComponent<TextMeshPro>();
            t.alignment = TextAlignmentOptions.Center;
            // 36 es el factor de TMP 3D: fontSize x 36 es el cuerpo renderizado. Con 0.00556
            // sale 0.200, el mismo tamaño que el Indicador de pad golpeado, que es el que se
            // valido en el visor como comodo de leer. Antes estaba en 0.576, casi el triple.
            t.fontSize  = tamano * 36f;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(0.6f, 0.12f);
            go.SetActive(false);
            globos[i].texto = t;
            globos[i].tr    = go.transform;
        }
    }

    /// Enciende un veredicto sobre el pad. Se llama desde el camino del golpe.
    public void Mostrar(HitJudge.Veredicto v, Vector3 posicionPad)
    {
        int i = siguiente;
        siguiente = (siguiente + 1) % globos.Length;

        ref Globo g = ref globos[i];
        g.texto.text  = v == HitJudge.Veredicto.Perfect ? "PERFECT"
                      : v == HitJudge.Veredicto.Good    ? "GOOD" : "MISS";
        g.texto.color = v == HitJudge.Veredicto.Perfect ? colorPerfect
                      : v == HitJudge.Veredicto.Good    ? colorGood : colorMiss;
        g.origen = posicionPad + Vector3.up * alturaSobrePad;
        g.tr.position = g.origen;
        g.nacio  = Time.unscaledTime;
        g.activo = true;
        g.tr.gameObject.SetActive(true);
    }

    void Update()
    {
        float ahora = Time.unscaledTime;
        for (int i = 0; i < globos.Length; i++)
        {
            if (!globos[i].activo) continue;
            float t = (ahora - globos[i].nacio) / Mathf.Max(0.05f, duracion);
            if (t >= 1f)
            {
                globos[i].activo = false;
                globos[i].tr.gameObject.SetActive(false);
                continue;
            }
            globos[i].tr.position = globos[i].origen + Vector3.up * (subida * t);

            var c = globos[i].texto.color;
            c.a = 1f - t * t;            // se mantiene legible y se va rápido al final
            globos[i].texto.color = c;

            // Mirando siempre a la cámara: un texto 3D visto de canto no se lee.
            if (camara != null)
                globos[i].tr.rotation = Quaternion.LookRotation(
                    globos[i].tr.position - camara.position, Vector3.up);
        }
    }
}
