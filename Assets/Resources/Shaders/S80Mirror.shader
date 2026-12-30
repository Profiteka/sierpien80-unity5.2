// Odbicie planarne budowli w wodzie: ta sama siatka rysowana po odbiciu względem lustra wody,
// lekko pofalowana, mieszana z wodą według współczynnika Fresnela i wzoru fal.
Shader "S80/Mirror"
{
    Properties
    {
        _Strength ("Sila odbicia", Float) = 0.85
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            ZTest LEqual
            Cull Front
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "S80Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Strength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 color : TEXCOORD1;
                float above : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 pw = TransformObjectToWorld(v.positionOS.xyz);
                half3 nw = TransformObjectToWorldNormal(v.normalOS);
                float above = pw.y - _S80Water.x;
                o.above = above;
                pw.y = _S80Water.x - above;
                float t = _S80Water.w;
                float wob = min(max(above, 0.0) * 0.035, 0.7);
                pw.x += sin(pw.y * 1.3 + t * 1.2 + pw.z * 0.11) * wob;
                pw.z += cos(pw.y * 1.1 + t * 0.9 + pw.x * 0.13) * wob;
                o.positionWS = pw;
                o.positionCS = TransformWorldToHClip(pw);
                half ndl = saturate(dot(nw, _S80LightDir.xyz));
                half3 amb = lerp(_S80AmbientGround.rgb, _S80AmbientSky.rgb, nw.y * 0.5 + 0.5);
                o.color = v.color.rgb * (amb + _S80SunColor.rgb * ndl) * v.color.a;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(i.above);
                float3 camWS = GetCurrentViewPosition();
                float3 ray = i.positionWS - camWS;
                float frac = saturate((camWS.y - _S80Water.x) / max(camWS.y - i.positionWS.y, 0.001));
                float2 surf = camWS.xz + ray.xz * frac;
                float t = _S80Water.w;
                half n = SAMPLE_TEXTURE2D(_S80Noise, sampler_S80Noise, surf * 0.06 + float2(t * 0.018, -t * 0.012)).r;
                half mask = smoothstep(0.28, 0.62, n);
                half3 V = normalize(-ray);
                half fres = 0.05 + 0.95 * pow(1.0 - saturate(V.y), 5.0);
                half3 col = S80ApplyFog(i.color * half3(0.72, 0.84, 0.86), i.positionWS, camWS);
                col = S80Grade(col);
                return half4(col, saturate(fres * mask * _Strength * 1.6));
            }
            ENDHLSL
        }
    }
}
