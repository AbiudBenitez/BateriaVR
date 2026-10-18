// Follaje de dos caras con recorte alfa, para URP.
//
// Reemplaza a "Fantasy Forest/StandardNoCulling", que es un surface shader de Built-in
// generado con Amplify y NO COMPILA EN URP: los surface shaders no existen fuera del
// pipeline antiguo, y el convertidor automático no los toca.
//
// AlphaToMask en vez de transparencia ordenada: el follaje no necesita mezcla, solo decidir
// si el fragmento existe. Ordenar transparencias cuesta y produce artefactos cuando dos hojas
// se cruzan, que en un árbol pasa constantemente.
Shader "Bateria/FollajeURP"
{
    Properties
    {
        _BaseMap("Textura", 2D) = "white" {}
        _BaseColor("Tinte", Color) = (1,1,1,1)
        _Cutoff("Umbral de recorte", Range(0,1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off              // las hojas se ven por las dos caras
            AlphaToMask On
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float  fogCoord   : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float  _Cutoff;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS   = TransformObjectToWorldNormal(v.normalOS);
                o.uv         = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogCoord   = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(c.a - _Cutoff);

                // La normal se invierte en la cara de atrás: sin esto, la mitad de cada hoja
                // se ilumina como si mirase al lado contrario y el árbol se ve parcheado.
                float3 n = normalize(frontFace ? i.normalWS : -i.normalWS);

                Light luz = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half difusa = saturate(dot(n, luz.direction)) * luz.shadowAttenuation;

                half3 ambiente = SampleSH(n);
                half3 rgb = c.rgb * (ambiente + luz.color * difusa);
                rgb = MixFog(rgb, i.fogCoord);
                return half4(rgb, 1.0);
            }
            ENDHLSL
        }

        // Sombras: sin este pase los árboles no proyectan nada y el suelo se ve plano.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vertS
            #pragma fragment fragS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float  _Cutoff;
            CBUFFER_END

            float3 _LightDirection;

            struct AS { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct VS { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            VS vertS(AS v)
            {
                VS o;
                float3 pWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = ApplyShadowBias(pWS, nWS, _LightDirection);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 fragS(VS i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a;
                clip(a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Lit"
}
