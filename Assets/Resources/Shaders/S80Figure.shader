// Shader powierzchni: opis przebiegów w pliku S80Surface.hlsl.
Shader "S80/Figure"
{
    Properties
    {
        _Tint ("Barwa", Color) = (1, 1, 1, 1)
        _Params ("Normalne, polysk, zabrudzenie, kaustyka", Vector) = (1, 1, 1, 0)
        _ColA ("Kurtka i skora", Vector) = (0.3, 0.3, 0.35, 0.3)
        _ColB ("Spodnie i wlosy", Vector) = (0.1, 0.1, 0.12, 0.2)
        _Anim ("Ruch", Vector) = (0, 0, 0, 0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex S80Vert
            #pragma fragment S80Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing
            #define S80_FIGURE
            #include "S80Surface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex S80ShadowVert
            #pragma fragment S80ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #define S80_FIGURE
            #include "S80Surface.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex S80DepthVert
            #pragma fragment S80DepthFrag
            #pragma multi_compile_instancing
            #define S80_FIGURE
            #include "S80Surface.hlsl"
            ENDHLSL
        }
    }
}
