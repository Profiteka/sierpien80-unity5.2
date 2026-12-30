// Powierzchnie bez światła: tła plansz, promień wskazywania, poświaty lamp, snopy światła, wygaszenie obrazu.
Shader "S80/Unlit"
{
    Properties
    {
        _Color ("Barwa", Color) = (1, 1, 1, 1)
        _Shape ("Ksztalt: 0 plaski, 1 poswiata, 2 snop", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 10
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        [Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "S80Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Shape;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : TEXCOORD0;
                float2 uv : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color * _Color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 c = i.color;
                if (_Shape > 0.5 && _Shape < 1.5)
                {
                    half r = saturate(1.0 - length(i.uv * 2.0 - 1.0));
                    c.a *= r * r;
                }
                else if (_Shape > 1.5)
                {
                    half side = saturate(1.0 - abs(i.uv.x * 2.0 - 1.0));
                    c.a *= side * side * saturate(1.0 - i.uv.y) ;
                }
                return c;
            }
            ENDHLSL
        }
    }
}
