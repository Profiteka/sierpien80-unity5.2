// Wspólne przebiegi shadera powierzchni: światło słońca z miękkim cieniem, światło lamp,
// mapy normalnych i chropowatości z tekstur proceduralnych, okluzja, rozpraszanie w skórze,
// światło krawędziowe, kaustyka przy wodzie, mgła wysokościowa.
// Wariant S80_FIGURE: postacie rysowane instancjami, ruch kończyn liczony w wierzchołkach.
#ifndef S80_SURFACE_INCLUDED
#define S80_SURFACE_INCLUDED

#include "S80Common.hlsl"

CBUFFER_START(UnityPerMaterial)
float4 _Tint;
float4 _Params;   // x: siła mapy normalnych, y: siła połysku, z: zabrudzenie, w: kaustyka
CBUFFER_END

#ifdef S80_FIGURE
UNITY_INSTANCING_BUFFER_START(S80Props)
    UNITY_DEFINE_INSTANCED_PROP(float4, _ColA)   // rgb: kurtka, a: odcień skóry
    UNITY_DEFINE_INSTANCED_PROP(float4, _ColB)   // rgb: spodnie, a: odcień włosów
    UNITY_DEFINE_INSTANCED_PROP(float4, _Anim)   // x: faza kroku, y: siła kroku, z: prawa ręka, w: lewa ręka
UNITY_INSTANCING_BUFFER_END(S80Props)
#endif

float3 _LightDirection;
float3 _LightPosition;

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    half4  color      : COLOR;
    float2 uv         : TEXCOORD0;
    float2 uv2        : TEXCOORD1;   // x: warstwa tekstury, y: świecenie
#ifdef S80_FIGURE
    float4 uv3        : TEXCOORD2;   // x: kończyna, y: położenie wzdłuż kończyny, z: miejsce w palecie
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3  normalWS   : TEXCOORD1;
    half4  tangentWS  : TEXCOORD2;
    half4  color      : TEXCOORD3;
    float4 uv         : TEXCOORD4;
    half3  lamp       : TEXCOORD5;
    half3  lampDir    : TEXCOORD6;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

struct SimpleVaryings
{
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

#ifdef S80_FIGURE
float3 S80RotX(float3 p, float3 pivot, float a)
{
    float s = sin(a);
    float c = cos(a);
    float3 d = p - pivot;
    return pivot + float3(d.x, d.y * c - d.z * s, d.y * s + d.z * c);
}

void S80Animate(inout float3 p, inout float3 n, float4 limbData, float4 anim)
{
    float limb = limbData.x;
    float along = limbData.y;
    float sw = sin(anim.x) * anim.y;
    float cw = cos(anim.x) * anim.y;
    float3 pivot = float3(0.0, 0.0, 0.0);
    float3 joint = float3(0.0, 0.0, 0.0);
    float swing = 0.0;
    float bend = 0.0;
    if (limb > 0.5 && limb < 1.5)
    {
        pivot = float3(-0.2, 1.45, 0.0);
        joint = float3(-0.22, 1.16, 0.0);
        swing = -sw * 0.5 + anim.w;
        bend = anim.w * 0.5 + abs(sw) * 0.25;
    }
    else if (limb > 1.5 && limb < 2.5)
    {
        pivot = float3(0.2, 1.45, 0.0);
        joint = float3(0.22, 1.16, 0.0);
        swing = sw * 0.5 + anim.z;
        bend = anim.z * 0.5 + abs(sw) * 0.25;
    }
    else if (limb > 2.5 && limb < 3.5)
    {
        pivot = float3(-0.09, 0.93, 0.0);
        joint = float3(-0.09, 0.5, 0.0);
        swing = sw * 0.55;
        bend = -max(cw, 0.0) * 0.85;
    }
    else if (limb > 3.5 && limb < 4.5)
    {
        pivot = float3(0.09, 0.93, 0.0);
        joint = float3(0.09, 0.5, 0.0);
        swing = -sw * 0.55;
        bend = -max(-cw, 0.0) * 0.85;
    }
    if (limb > 0.5 && limb < 4.5)
    {
        if (along > 0.5)
        {
            p = S80RotX(p, joint, -bend);
            n = S80RotX(n, float3(0.0, 0.0, 0.0), -bend);
        }
        p = S80RotX(p, pivot, -swing);
        n = S80RotX(n, float3(0.0, 0.0, 0.0), -swing);
    }
    // Lekkie kołysanie stojących i unoszenie się w kroku.
    float sway = sin(_S80Water.w * 0.8 + anim.x * 3.0) * 0.006 * (1.0 - saturate(anim.y));
    p.x += sway * p.y;
    p.y += abs(sw) * 0.022;
}

half3 S80Palette(half3 vc, float slot, float4 colA, float4 colB)
{
    half3 c = vc;
    if (slot > 0.5 && slot < 1.5)
    {
        c *= colA.rgb;
    }
    else if (slot > 1.5 && slot < 2.5)
    {
        c *= colB.rgb;
    }
    else if (slot > 2.5 && slot < 3.5)
    {
        c *= lerp(half3(0.72, 0.42, 0.28), half3(0.5, 0.26, 0.16), colA.a);
    }
    else if (slot > 3.5)
    {
        c *= lerp(half3(0.012, 0.008, 0.006), half3(0.28, 0.22, 0.15), colB.a);
    }
    return c;
}
#endif

void S80Deform(inout Attributes v, out half3 col)
{
    col = v.color.rgb;
#ifdef S80_FIGURE
    float4 anim = UNITY_ACCESS_INSTANCED_PROP(S80Props, _Anim);
    float3 p = v.positionOS.xyz;
    float3 n = v.normalOS;
    S80Animate(p, n, v.uv3, anim);
    v.positionOS.xyz = p;
    v.normalOS = n;
    col = S80Palette(col, v.uv3.z, UNITY_ACCESS_INSTANCED_PROP(S80Props, _ColA), UNITY_ACCESS_INSTANCED_PROP(S80Props, _ColB));
#endif
}

Varyings S80Vert(Attributes v)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    half3 col;
    S80Deform(v, col);
    float3 pw = TransformObjectToWorld(v.positionOS.xyz);
    o.positionWS = pw;
    o.positionCS = TransformWorldToHClip(pw);
    o.normalWS = TransformObjectToWorldNormal(v.normalOS);
    o.tangentWS = half4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
    o.color = half4(col * _Tint.rgb, v.color.a);
    o.uv = float4(v.uv, v.uv2);
    half3 lamp;
    half3 lampDir;
    S80Lamps(pw, lamp, lampDir);
    o.lamp = lamp;
    o.lampDir = lampDir;
    return o;
}

half4 S80Frag(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    float layer = i.uv.z;
    half4 al = SAMPLE_TEXTURE2D_ARRAY(_S80Albedo, sampler_S80Albedo, i.uv.xy, layer);
    half4 nr = SAMPLE_TEXTURE2D_ARRAY(_S80Normal, sampler_S80Normal, i.uv.xy, layer);
    half4 wn = SAMPLE_TEXTURE2D(_S80Noise, sampler_S80Noise, i.positionWS.xz * 0.037 + i.positionWS.yy * float2(0.029, 0.017));

    float3 camWS = GetCurrentViewPosition();
    half3 V = normalize(camWS - i.positionWS);
    half3 Ng = normalize(i.normalWS);
    half3 T = normalize(i.tangentWS.xyz - Ng * dot(i.tangentWS.xyz, Ng) + half3(0.0001, 0.0, 0.0));
    half3 B = cross(Ng, T) * i.tangentWS.w;
    half2 nxy = (nr.xy * 2.0 - 1.0) * _Params.x;
    half3 N = normalize(T * nxy.x + B * nxy.y + Ng);

    half wear = _Params.z;
    half stain = lerp(1.0, 0.52 + wn.a * 0.9, wear);
    half3 base = i.color.rgb * al.rgb * 2.0 * stain;
    half ao = i.color.a * lerp(1.0, al.a, 0.85);
    half rough = saturate(nr.b + (wn.g - 0.5) * 0.3 * wear);
    half metal = nr.a;
    half gloss = 1.0 - rough;
    half skin = (layer > 6.5 && layer < 7.5) ? 1.0 : 0.0;

    // Słońce z miękkim cieniem.
    half3 L = _S80LightDir.xyz;
    half3 sun = _S80SunColor.rgb;
    half ndl = dot(N, L);
    half diff = saturate(ndl);
    half shadow = S80SunShadow(i.positionWS);

    // Rozpraszanie podpowierzchniowe w skórze: światło zawija się za granicę cienia i czerwienieje.
    half wrap = saturate((ndl + 0.5) / 1.5);
    half3 sss = half3(1.0, 0.3, 0.16) * (wrap - diff) * 0.9;
    half3 direct = sun * shadow * (half3(diff, diff, diff) + sss * skin);

    half3 amb = lerp(_S80AmbientGround.rgb, _S80AmbientSky.rgb, N.y * 0.5 + 0.5) * ao;

    // Lampy: natężenie z wierzchołków, kierunek przeważający dla mapy normalnych.
    half lampLum = S80Luma(i.lamp);
    half3 Ld = normalize(i.lampDir + half3(0.0, 0.0001, 0.0));
    half directional = saturate(length(i.lampDir) / max(lampLum, 0.0001));
    half lndl = dot(N, Ld);
    half lampWrap = saturate((lndl + 0.5) / 1.5);
    half lw = lerp(0.5, lerp(saturate(lndl * 0.85 + 0.15), lampWrap, skin), directional);
    half3 lamp = i.lamp * lw * lerp(1.0, ao, 0.6);
    lamp += i.lamp * half3(1.0, 0.3, 0.16) * (lampWrap - saturate(lndl)) * 0.6 * skin * directional;

    // Połysk według mapy chropowatości.
    half sp = exp2(gloss * 9.0 + 1.0);
    half norm = (sp * 0.04 + 0.04) * gloss;
    half3 specCol = lerp(half3(0.04, 0.04, 0.04), base, metal);
    half3 H = normalize(L + V);
    half3 spec = specCol * pow(saturate(dot(N, H)), sp) * norm * sun * shadow * diff;
    half3 Hl = normalize(Ld + V);
    spec += specCol * pow(saturate(dot(N, Hl)), sp) * norm * i.lamp * directional * saturate(lndl * 4.0);

    // Odbicie nieba i światło krawędziowe (Fresnel).
    half fres = pow(1.0 - saturate(dot(N, V)), 4.0);
    half3 R = reflect(-V, N);
    half3 env = lerp(_S80SkyHorizon.rgb, _S80SkyZenith.rgb, saturate(R.y * 1.5));
    env = lerp(env, _S80SkyGround.rgb, saturate(-R.y * 3.0));
    spec += env * (specCol * gloss * gloss * 1.5 + fres * gloss * gloss * 0.5) * ao;
    spec *= _Params.y;
    half3 rim = _S80Rim.rgb * (_S80Rim.a * fres * (0.35 + 0.65 * ao)) * (base * 0.8 + 0.06);
    rim += i.lamp * fres * 0.35 * (base * 0.8 + 0.05) * ao;

    half3 col = base * (1.0 - metal * 0.6) * (direct + amb + lamp) + spec + rim;
    col += i.color.rgb * al.rgb * 2.0 * i.uv.w;

    // Kaustyka: światło odbite od fal na ścianach tuż nad wodą.
    half cstr = _S80Water.y * _Params.w;
    float2 cuv = float2(i.positionWS.x + i.positionWS.z, i.positionWS.y * 1.3 + i.positionWS.z * 0.2) * 0.09;
    float2 cdx = ddx(cuv);
    float2 cdy = ddy(cuv);
    if (cstr > 0.001)
    {
        float hgt = i.positionWS.y - _S80Water.x;
        half m = saturate(1.0 - hgt / 7.0) * step(0.0, hgt);
        float t = _S80Water.w;
        half c1 = SAMPLE_TEXTURE2D_GRAD(_S80Noise, sampler_S80Noise, cuv + float2(t * 0.021, t * 0.013), cdx, cdy).r;
        half c2 = SAMPLE_TEXTURE2D_GRAD(_S80Noise, sampler_S80Noise, cuv * 1.31 - float2(t * 0.017, t * 0.019), cdx * 1.31, cdy * 1.31).g;
        half ca = pow(saturate(1.0 - abs(c1 - c2) * 5.0), 6.0);
        col += base * sun * (ca * m * m * cstr * 2.0);
    }

    col = S80ApplyFog(col, i.positionWS, camWS);
    col = S80Grade(col);
    return half4(col, 1.0);
}

SimpleVaryings S80ShadowVert(Attributes v)
{
    SimpleVaryings o = (SimpleVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    half3 col;
    S80Deform(v, col);
    float3 pw = TransformObjectToWorld(v.positionOS.xyz);
    float3 nw = TransformObjectToWorldNormal(v.normalOS);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 ld = normalize(_LightPosition - pw);
#else
    float3 ld = _LightDirection;
#endif
    o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(pw, nw, ld)));
    return o;
}

half4 S80ShadowFrag(SimpleVaryings i) : SV_Target
{
    return 0;
}

SimpleVaryings S80DepthVert(Attributes v)
{
    SimpleVaryings o = (SimpleVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    half3 col;
    S80Deform(v, col);
    o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
    return o;
}

half4 S80DepthFrag(SimpleVaryings i) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    return i.positionCS.z;
}

#endif
