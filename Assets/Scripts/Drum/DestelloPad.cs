using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// Ilumina el pad golpeado durante un instante.
///
/// HASTA AHORA UN GOLPE NO PRODUCIA NINGUNA SENAL VISUAL. Solo sonido, haptico y el texto del
/// veredicto. PadVisual, pese al nombre, solo sincroniza geometria: no sabe de golpes.
///
/// Lo descubrio el tutorial. Sus demostraciones eran inaudibles de ubicar —se oia un golpe y
/// no habia forma de saber en que pieza—, y el registro lo dijo con numeros: tres intentos
/// fallidos en cada uno de los tres primeros pasos.
///
/// No filtra por mano. Es realimentacion, no medicion: la demostracion TIENE que iluminar, y
/// de hecho ilumina mas tiempo, porque esta ensenando y no compite con nada.
public sealed class DestelloPad : DrumHitSink
{
    [SerializeField, Tooltip("Los pads que se iluminan.")]
    DrumPad[] pads;

    [SerializeField, Tooltip("Color del destello de un golpe del jugador.")]
    Color colorJugador = new Color(1.00f, 0.95f, 0.70f);

    [SerializeField, Tooltip("Color del destello de una demostración del tutorial. Distinto " +
                             "a propósito: quien mira tiene que poder distinguir lo que hace " +
                             "el sistema de lo que hace él.")]
    Color colorDemo = new Color(0.55f, 0.95f, 1.00f);

    [SerializeField, Tooltip("Cuánto dura el destello de un golpe propio, en segundos.")]
    float duracionJugador = 0.18f;

    [SerializeField, Tooltip("Cuánto dura el de una demostración. Más largo porque está " +
                             "enseñando y no compite con ningún otro estímulo.")]
    float duracionDemo = 0.55f;

    sealed class Objetivo
    {
        public Renderer Render;
        public MaterialPropertyBlock Bloque;
        public Color Base;
        public Color Destello;
        public float Restante;
        public float Duracion;
    }

    readonly Dictionary<DrumPad, Objetivo> objetivos = new Dictionary<DrumPad, Objetivo>();
    readonly List<Objetivo> activos = new List<Objetivo>();

    static readonly int IdColor = Shader.PropertyToID("_BaseColor");
    static readonly int IdColorViejo = Shader.PropertyToID("_Color");

    void Awake()
    {
        if (pads == null || pads.Length == 0)
        {
            Debug.LogError($"[DestelloPad] '{name}' no tiene pads: los golpes no iluminarian " +
                           "nada y no habria ningun aviso al ocurrir.", this);
            return;
        }

        // TODO el trabajo de preparacion va aqui. En el camino del golpe no puede haber ni una
        // asignacion: un tiron del recolector de basura cuesta fotogramas, y los fotogramas
        // son latencia.
        foreach (var p in pads)
        {
            if (p == null) continue;
            var pv = p.GetComponent<PadVisual>();
            var t = pv != null ? pv.Piel : p.transform;
            var r = t != null ? t.GetComponent<Renderer>() : null;
            if (r == null)
            {
                Debug.LogWarning($"[DestelloPad] '{p.name}' no tiene malla visible donde " +
                                 "iluminar; se omite.", p);
                continue;
            }

            var mat = r.sharedMaterial;
            Color baseColor = Color.white;
            if (mat != null)
            {
                if (mat.HasProperty(IdColor)) baseColor = mat.GetColor(IdColor);
                else if (mat.HasProperty(IdColorViejo)) baseColor = mat.GetColor(IdColorViejo);
            }

            objetivos[p] = new Objetivo
            {
                Render = r,
                Bloque = new MaterialPropertyBlock(),
                Base = baseColor,
            };
        }
    }

    public override void Handle(in DrumHit hit)
    {
        if (hit.Pad == null) return;
        if (!objetivos.TryGetValue(hit.Pad, out var o)) return;

        bool deMano = HapticSink.VieneDeUnaMano(hit.Hand);
        o.Destello = deMano ? colorJugador : colorDemo;
        o.Duracion = deMano ? duracionJugador : duracionDemo;
        o.Restante = o.Duracion;

        if (!activos.Contains(o)) activos.Add(o);
    }

    void Update()
    {
        for (int i = activos.Count - 1; i >= 0; i--)
        {
            var o = activos[i];
            o.Restante -= Time.deltaTime;

            float t = o.Duracion > 0f ? Mathf.Clamp01(o.Restante / o.Duracion) : 0f;
            Pintar(o, Color.Lerp(o.Base, o.Destello, t));

            if (o.Restante <= 0f)
            {
                Pintar(o, o.Base);
                activos.RemoveAt(i);
            }
        }
    }

    static void Pintar(Objetivo o, Color c)
    {
        // MaterialPropertyBlock y no material.color: tocar .color instancia el material, y un
        // material por pad rompe el agrupado de dibujados que el visor necesita.
        o.Render.GetPropertyBlock(o.Bloque);
        o.Bloque.SetColor(IdColor, c);
        o.Bloque.SetColor(IdColorViejo, c);
        o.Render.SetPropertyBlock(o.Bloque);
    }
}
