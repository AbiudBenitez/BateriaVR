using TMPro;
using UnityEngine;

/// Un rótulo corto sobre el kit, uno por paso.
///
/// LA MEDIDA 6 SE LEYO MAL. Dice que el usuario comprenda EL USO «sin instrucción escrita»,
/// y de ahí se concluyó que el tutorial tenía que ser mudo. Habla del juego, no del tutorial:
/// un tutorial es instrucción por definición, y la mala lectura costó seis ciclos de prueba
/// en el visor con un tutorial que nadie entendía.
///
/// Son cuatro frases de tres o cuatro palabras. No explican el juego: enmarcan qué hacer con
/// lo que se acaba de ver.
public sealed class RotuloTutorial : MonoBehaviour
{
    [SerializeField, Tooltip("Dónde aparece. Se ancla al kit, no a la cámara: un rótulo " +
                             "pegado a la vista estorba en cuanto el jugador mira a otro lado.")]
    Transform ancla;

    [SerializeField, Tooltip("Altura sobre el ancla, en metros.")]
    float altura = 0.55f;

    [SerializeField, Tooltip("Tamaño de la letra, EN METROS: es texto 3D, no de pantalla.")]
    float tamano = 0.045f;

    [SerializeField] Color color = new Color(0.90f, 0.96f, 1.00f);

    TMP_Text texto;

    void Awake()
    {
        var go = new GameObject("RotuloTutorial");
        go.transform.SetParent(transform, false);

        texto = go.AddComponent<TextMeshPro>();
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontSize = 1f;
        texto.color = color;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        go.transform.localScale = Vector3.one * tamano;

        Colocar();
        Mostrar(null);
    }

    void Colocar()
    {
        Vector3 origen = ancla != null ? ancla.position : transform.position;
        texto.transform.position = origen + Vector3.up * altura;
    }

    void LateUpdate()
    {
        if (texto == null || !texto.gameObject.activeSelf) return;

        // Mira a la cámara, pero solo girando en horizontal: inclinarlo para seguir la cabeza
        // lo deja torcido cuando el jugador mira hacia abajo al kit, que es la mayor parte
        // del tiempo.
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 d = texto.transform.position - cam.transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.0001f)
            texto.transform.rotation = Quaternion.LookRotation(d, Vector3.up);
    }

    /// Enseña una frase. Con null o vacío, lo esconde.
    public void Mostrar(string frase)
    {
        if (texto == null) return;
        bool hay = !string.IsNullOrEmpty(frase);
        texto.gameObject.SetActive(hay);
        if (hay)
        {
            texto.text = frase;
            Colocar();
        }
    }
}
