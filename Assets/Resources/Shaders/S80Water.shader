// Morze: fale z kilku warstw szumu, odbicie nieba i chmur liczone dla odbitego promienia (lustro płaskie),
// odblask słońca, współczynnik Fresnela, mgła. Odbicia budowli rysuje shader S80/Mirror.
Shader "S80/Water"
{
    Properties
    {
        _Deep ("Barwa glebi", Color) = (0.02, 0.06, 0.07, 1)
        _Scatter ("Barwa rozproszenia", Color) = (0.05, 0.12, 0.11, 1)
        _Wave ("Stromosc fal, sila odblasku", Vector) = (0.55, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "S80Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Deep;
            float4 _Scatter;
            float4 _Wave;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 camWS = GetCurrentViewPosition();
                float3 toCam = camWS - i.positionWS;
                float dist = length(toCam);
                half3 V = toCam / max(dist, 0.001);
                float t = _S80Water.w;
                float2 p = i.positionWS.xz;

                // Nachylenie fal: trzy warstwy szumu o różnej skali i dwie długie fale.
                half2 s1 = SAMPLE_TEXTURE2D(_S80Noise, sampler_S80Noise, p * 0.019 + float2(t * 0.010, t * 0.006)).rg - 0.5;
                half2 s2 = SAMPLE_TEXTURE2D(_S80Noise, sampler_S80Noise, p * 0.077 + float2(-t * 0.021, t * 0.016)).ba - 0.5;
                half2 s3 = SAMPLE_TEXTURE2D(_S80Noise, sampler_S80Noise, p * 0.29 + float2(t * 0.047, -t * 0.039)).rg - 0.5;
                half2 swell = float2(0.05, 0.021) * cos(dot(p, float2(0.05, 0.021)) + t * 0.8) * 1.1
                            + float2(-0.017, 0.043) * cos(dot(p, float2(-0.017, 0.043)) + t * 0.6) * 0.9;
                half2 slope = (s1 * 0.55 + s2 * 0.4 + s3 * 0.25) * _Wave.x + swell;
                half3 N = normalize(half3(-slope.x, 1.0, -slope.y));

                half3 R = reflect(-V, N);
                R.y = abs(R.y) + 0.002;
                half3 sky = S80Sky(R, 1.0, 1.0);
                half fres = 0.02 + 0.98 * pow(1.0 - saturate(dot(N, V)), 5.0);
                half3 body = _Deep.rgb + _Scatter.rgb * saturate(0.4 + slope.x * 2.0 + slope.y * 2.0) * (_S80AmbientSky.rgb + _S80SunColor.rgb * 0.25);

                // Odblask słońca na falach: wąski połysk rozciągnięty przez nachylenie fal.
                half3 H = normalize(_S80SunDir.xyz + V);
                half ndh = saturate(dot(N, H));
                half power = lerp(420.0, 90.0, saturate(dist / 900.0));
                half glit = pow(ndh, power) * 9.0 + pow(ndh, 28.0) * 0.35;
                half3 col = lerp(body, sky, fres) + _S80SunColor.rgb * (glit * _S80SunDir.w * _Wave.y);

                col = S80ApplyFog(col, i.positionWS, camWS);
                col = S80Grade(col);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
