// La cortinilla: un color plano con alfa que tapa TODO lo que haya detrás.
//
// EXISTE PORQUE «Universal Render Pipeline/Unlit» NO TIENE `_ZTest`. Se intentó montar la
// cortinilla con ese shader y poniéndole `_ZTest = Always` por código; el material salió sin esa
// propiedad —no la tiene, y la asignación se perdió sin una queja—, así que la esfera quedaba
// sometida a la prueba de profundidad. El resultado habría sido una cortinilla que tapa el
// bosque y el kit, porque están lejos, pero NO la baqueta ni el rótulo que caen más cerca que
// ella: negro con cosas flotando encima, y solo se vería con el visor puesto.
//
// Aquí las tres decisiones que importan están escritas en el shader y no se pueden perder al
// configurar un material:
//
//   ZTest Always  tapa lo que haya delante y lo que haya detrás. Es lo que hace que la
//                 cortinilla cubra también el rótulo del tutorial, que está anclado al mundo.
//   ZWrite Off    no escribe profundidad: si la escribiera, el texto que va DENTRO de la esfera
//                 quedaría recortado por ella.
//   Cull Off      la esfera se mira desde dentro, así que hace falta la cara interior.
//
// Y LAS MACROS DE ESTÉREO NO SON DECORACIÓN. El Quest renderiza los dos ojos en una sola pasada
// instanciada. Un shader escrito sin `UNITY_VERTEX_OUTPUT_STEREO` se dibuja en un ojo y en el
// otro no: en el editor se ve perfecto —hay una sola cámara— y en el visor la despedida saldría
// con un ojo en negro y el otro mirando la escena, que además marea.
Shader "Bateria/Cortinilla"
{
    Properties
    {
        _BaseColor("Negro con alfa", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Overlay"
        }

        Pass
        {
            Name "Cortinilla"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // En el búfer por material, que es lo que pide el SRP Batcher. Fuera de él, cada
            // cambio de alfa rompería el lote: son 60 cambios por segundo durante el fundido.
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            Varyings vert(Attributes entrada)
            {
                Varyings salida;
                UNITY_SETUP_INSTANCE_ID(entrada);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(salida);
                salida.positionCS = TransformObjectToHClip(entrada.positionOS.xyz);
                return salida;
            }

            half4 frag(Varyings entrada) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(entrada);
                return _BaseColor;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
