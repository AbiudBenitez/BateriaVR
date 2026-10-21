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

    [SerializeField, Tooltip("Cuerpo renderizado de la letra. El Indicador de pad golpeado " +
                             "esta en 0.200 y se valido en el visor como comodo; este va algo " +
                             "mas grande porque esta mas lejos y es la instruccion principal. " +
                             "Estaba en 0.045 y luego en 0.30, y las dos veces se reporto " +
                             "como pequeno en el visor. El Indicador esta MUCHO mas cerca de " +
                             "la cara que este rotulo, que vive medio metro por encima del " +
                             "kit: a igual cuerpo, el que esta lejos se ve menor.")]
    float tamano = 0.60f;

    [SerializeField] Color color = new Color(0.90f, 0.96f, 1.00f);

    TMP_Text texto;

    void Awake()
    {
        // EL ANCLA SE VALIDA. Sin ella el rotulo cae en (0, altura, 0) —pegado al suelo, en el
        // origen— y no lo dice nadie: el fallback de Colocar() es silencioso. Mientras el ancla
        // era un pad del kit el descuido era casi inofensivo; desde que apunta al panel del
        // marcador, que vive en otra rama de la jerarquia, basta que alguien reconstruya ese
        // panel para dejar la referencia colgando.
        //
        // Es el mismo guardian que llevan DrumHitFanout, StickTracker y DrumVoice, y por la
        // misma razon: en este proyecto los sintomas nunca se parecen a sus causas.
        if (ancla == null)
            Debug.LogError("[RotuloTutorial] Sin ancla. El rotulo va a aparecer en el suelo, en " +
                           "el origen. Pasa 'Batería/Montar tutorial' para cablearlo.", this);

        var go = new GameObject("RotuloTutorial");
        go.transform.SetParent(transform, false);

        texto = go.AddComponent<TextMeshPro>();
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontSize = tamano;
        texto.color = color;

        // CONTORNO OSCURO. El rotulo flota contra el bosque, que tiene zonas claras y oscuras,
        // y un texto de un solo color se pierde en una de las dos. El borde lo despega de
        // cualquier fondo sin tener que oscurecer la escena.
        texto.fontMaterial.EnableKeyword("OUTLINE_ON");
        texto.outlineColor = new Color32(10, 14, 20, 255);
        texto.outlineWidth = 0.22f;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        // La escala queda en 1: el tamaño va en fontSize. Mezclar los dos hacia imposible
        // comparar un texto con otro, que es como el rotulo acabo cuatro veces mas pequeno
        // que el Indicador sin que se notara.
        go.transform.localScale = Vector3.one;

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
