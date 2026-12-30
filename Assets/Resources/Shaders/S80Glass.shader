// Szyba: brud i zacieki z szumu, odbicie nieba według Fresnela, poświata słońca w zabrudzeniach.
Shader "S80/Glass"
{
    Properties
    {
        _Dirt ("Zabrudzenie", Float) = 0.6
        _DirtColor ("Barwa brudu", Color) = (0.35, 0.33, 0.28, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "S80Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Dirt;
            float4 _DirtColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 camWS = GetCurrentViewPosition();
                half3 V = normalize(camWS - i.positionWS);
                half3 N = normalize(i.normalWS);
                N = dot(N, V) < 0.0 ? -N : N;
                half streak = SAMPLE_TEXTURE2D(_S80Noise, sampler_S80Noise, i.uv * float2(1.1, 0.13)).r;
                half blot = SAMPLE_TEXTURE2D(_S80Noise, sampler_S80Noise, i.uv * 0.37).g;
                half dirt = saturate((streak * 0.55 + blot * 0.65 - 0.5) * 1.8);
                dirt = saturate(dirt + (1.0 - i.color.a) * 0.9) * _Dirt;
                half fres = 0.03 + 0.97 * pow(1.0 - saturate(dot(N, V)), 5.0);
                half glare = pow(saturate(dot(-V, _S80SunDir.xyz)), 6.0);
                half3 dirtLight = lerp(_S80AmbientGround.rgb, _S80AmbientSky.rgb, 0.6) + _S80SunColor.rgb * glare * 1.4;
                half dirtAlpha = dirt * 0.4;
                half3 refl = S80Sky(reflect(-V, N), 0.0, 0.0) * fres * 0.45;
                half3 col = _DirtColor.rgb * dirtLight * dirtAlpha + refl;
                half alpha = saturate(dirtAlpha + fres * 0.4 + 0.015);
                col = S80Grade(col / max(alpha, 0.001)) * alpha;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
