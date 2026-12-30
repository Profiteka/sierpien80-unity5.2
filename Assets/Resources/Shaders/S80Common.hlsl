// Wspólne funkcje shaderów: niebo, chmury, mgła, światło lamp, korekta barw.
#ifndef S80_COMMON_INCLUDED
#define S80_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

// Wartości ustawiane ze skryptu (Env.cs) dla całej sceny.
float4 _S80SunDir;        // xyz: kierunek do słońca, w: jasność tarczy
float4 _S80SunColor;      // rgb: barwa światła słońca
float4 _S80LightDir;      // xyz: kierunek światła używany do cieniowania i cieni
float4 _S80SkyZenith;
float4 _S80SkyHorizon;
float4 _S80SkyGround;
float4 _S80AmbientSky;
float4 _S80AmbientGround;
float4 _S80FogColor;      // rgb, a: gęstość przy ziemi
float4 _S80FogParams;     // x: zanik z wysokością, y: wysokość podstawy, z: rozświetlenie od słońca, w: największe zamglenie
float4 _S80Water;         // x: poziom wody, y: siła kaustyki, z: x nabrzeża, w: czas
float4 _S80Cloud;         // x: pokrycie, y: miękkość brzegu, z: prędkość, w: jasność
float4 _S80Grade;         // x: nasycenie, y: kontrast, z: ekspozycja, w: ocieplenie
float4 _S80Rim;           // rgb: barwa światła krawędziowego, a: siła
float4 _S80Shadow;        // x: 1 gdy cienie słońca są włączone
#define S80_MAX_LAMPS 12
float4 _S80LampPos[S80_MAX_LAMPS];   // xyz, w: zasięg
float4 _S80LampCol[S80_MAX_LAMPS];
float4 _S80LampInfo;      // x: liczba lamp

TEXTURE2D(_S80Noise);          SAMPLER(sampler_S80Noise);
TEXTURE2D_ARRAY(_S80Albedo);   SAMPLER(sampler_S80Albedo);
TEXTURE2D_ARRAY(_S80Normal);   SAMPLER(sampler_S80Normal);

half S80Luma(half3 c)
{
    return dot(c, half3(0.299, 0.587, 0.114));
}

// Chmury z szumu proceduralnego: warstwa na umownej wysokości, oświetlona od strony słońca.
half4 S80Clouds(float3 dir)
{
    float y = max(dir.y, 0.0) + 0.07;
    float2 uv = dir.xz / y;
    float t = _S80Water.w * _S80Cloud.z;
    half n1 = SAMPLE_TEXTURE2D(_S80Noise, sampler_S80Noise, uv * 0.031 + float2(t, t * 0.4)).r;
    half n2 = SAMPLE_TEXTURE2D(_S80Noise, sampler_S80Noise, uv * 0.097 + float2(-t * 1.6, t)).g;
    half n3 = SAMPLE_TEXTURE2D(_S80Noise, sampler_S80Noise, uv * 0.29 + float2(t * 2.3, -t * 1.1)).b;
    half d = n1 * 0.58 + n2 * 0.3 + n3 * 0.12;
    half edge = 1.0 - _S80Cloud.x;
    half a = smoothstep(edge, edge + _S80Cloud.y, d);
    a *= smoothstep(0.0, 0.1, dir.y);
    half sd = saturate(dot(normalize(dir), _S80SunDir.xyz));
    half3 lit = (_S80SkyHorizon.rgb * 0.75 + _S80SunColor.rgb * (0.22 + 0.9 * pow(sd, 4.0))) * _S80Cloud.w;
    half3 core = _S80SkyZenith.rgb * 0.6 + _S80SkyHorizon.rgb * 0.18;
    half3 c = lerp(lit, core, saturate((d - edge) * 2.4));
    return half4(c, a);
}

// Barwa nieba w danym kierunku: gradient, poświata słońca, tarcza, chmury, zamglenie przy horyzoncie.
half3 S80Sky(float3 dir, half sunDisc, half clouds)
{
    dir = normalize(dir);
    half h = dir.y;
    half3 col = lerp(_S80SkyHorizon.rgb, _S80SkyZenith.rgb, pow(saturate(h), 0.42));
    half sd = saturate(dot(dir, _S80SunDir.xyz));
    half3 sun = _S80SunColor.rgb * _S80SunDir.w;
    col += sun * (pow(sd, 5.0) * 0.16 + pow(sd, 40.0) * 0.42);
    col += sun * smoothstep(0.99955, 0.9998, sd) * 5.0 * sunDisc;
    if (clouds > 0.5)
    {
        half4 cl = S80Clouds(dir);
        col = lerp(col, cl.rgb, cl.a);
    }
    half haze = saturate(1.0 - h * 9.0);
    half3 fc = _S80FogColor.rgb + _S80SunColor.rgb * pow(sd, 8.0) * _S80FogParams.z;
    col = lerp(col, fc, haze * haze * _S80FogParams.w);
    col = lerp(col, _S80SkyGround.rgb, saturate(-h * 5.0));
    return col;
}

// Mgła wysokościowa liczona wzorem (całka gęstości wzdłuż promienia), bez próbkowania objętości.
half S80FogAmount(float3 posWS, float3 camWS)
{
    float3 d = posWS - camWS;
    float len = length(d);
    float k = _S80FogParams.x;
    float h0 = max(camWS.y - _S80FogParams.y, -40.0);
    float t = k * d.y;
    float f = abs(t) > 0.0005 ? (1.0 - exp(-t)) / t : 1.0;
    float opt = _S80FogColor.a * exp(-k * h0) * f * len;
    return min(1.0 - exp(-opt), _S80FogParams.w);
}

half3 S80ApplyFog(half3 col, float3 posWS, float3 camWS)
{
    half amount = S80FogAmount(posWS, camWS);
    float3 v = normalize(posWS - camWS);
    half sd = saturate(dot(v, _S80SunDir.xyz));
    half3 fc = _S80FogColor.rgb + _S80SunColor.rgb * pow(sd, 8.0) * _S80FogParams.z;
    return lerp(col, fc, amount);
}

// Światło lamp: suma natężeń i kierunek przeważający, liczone w wierzchołkach.
void S80Lamps(float3 posWS, out half3 light, out half3 dirSum)
{
    light = 0;
    dirSum = 0;
    int n = (int)_S80LampInfo.x;
    for (int i = 0; i < S80_MAX_LAMPS; i++)
    {
        if (i < n)
        {
            float3 L = _S80LampPos[i].xyz - posWS;
            float d2 = dot(L, L);
            float r = _S80LampPos[i].w;
            float att = saturate(1.0 - d2 / (r * r));
            att *= att;
            half3 c = _S80LampCol[i].rgb * att;
            dirSum += L * rsqrt(max(d2, 0.0001)) * S80Luma(c);
            light += c;
        }
    }
}

// Cień słońca z kaskadowej mapy cieni (miękki), z wygaszeniem na końcu zasięgu.
half S80SunShadow(float3 posWS)
{
    half sh = 1.0;
    if (_S80Shadow.x > 0.5)
    {
        float4 sc = TransformWorldToShadowCoord(posWS, false);
        sh = SampleMainLightRealtimeShadow(sc, false);
        sh = lerp(sh, 1.0, GetMainLightShadowFade(posWS));
    }
    return sh;
}

// Krzywa filmowa i korekta barw: lekko spłowiały obraz, ciepłe światła.
half3 S80Grade(half3 c)
{
    c = max(c, 0.0) * _S80Grade.z;
    c = (c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14);
    half l = S80Luma(c);
    c = lerp(half3(l, l, l), c, _S80Grade.x);
    c = (c - 0.18) * _S80Grade.y + 0.18;
    c *= half3(1.0 + _S80Grade.w, 1.0, 1.0 - _S80Grade.w);
    return saturate(c);
}

#endif
