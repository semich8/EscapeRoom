// SnakeRoom/BakedPBR (V10): SnakeRoom/Baked (the lobby / corridor / treasure room shader: light is baked into the textures, one fixed light direction, no scene lights, no flicker)
// plus "PBR-lite" detail: a bump from a small detail normal map, a soft highlight from the fixed light, a cheap reflection and a little cavity darkening.
// Same properties as SnakeRoom/Baked, so a material switches between them without losing its settings. Quest 2: one extra texture read, one pass.
Shader "SnakeRoom/BakedPBR"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _Color ("Unused (other scripts read it)", Color) = (1, 1, 1, 1)
        _Ambient ("Ambient (0..1)", Range(0, 1.5)) = 0.62
        _Diffuse ("Fixed light strength (0..1.5)", Range(0, 1.5)) = 0.4
        _LightDir ("Fixed light direction (world)", Vector) = (0.35, 0.8, 0.45, 0)
        [Header(V10 surface detail)]
        _DetailNormal ("Detail normal (RGB = normal, A = cavity)", 2D) = "bump" {}
        _DetailMode ("Detail mode (0 = world planar, 1 = mesh UV, 2 = matching scan set: colour + normal + mask, world planar)", Range(0, 2)) = 0
        _DetailTiling ("World mode: metres per tile", Float) = 1.6
        _DetailUVScale ("Mesh mode: tiles per UV", Float) = 4
        _DetailStrength ("Bump strength", Range(0, 2)) = 1
        _Smoothness ("Smoothness (soft highlights)", Range(0, 1)) = 0.3
        _Metallic ("Metallic (tints the highlights with the colour)", Range(0, 1)) = 0
        _EnvStrength ("Reflection strength", Range(0, 1)) = 0.15
        _MaskMap ("Scan mask (R occlusion, G roughness), mode 2 only", 2D) = "white" {}
        _Cavity ("Cavity darkening", Range(0, 1)) = 0.6
        [HideInInspector] _V10Applied ("V10 marker", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DetailNormal);
            SAMPLER(sampler_DetailNormal);
            TEXTURE2D(_MaskMap);
            SAMPLER(sampler_MaskMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Ambient;
                half _Diffuse;
                float4 _LightDir;
                float _DetailMode;
                float _DetailTiling;
                float _DetailUVScale;
                float _DetailStrength;
                float _Smoothness;
                float _Metallic;
                float _EnvStrength;
                float _Cavity;
                float _V10Applied;
            CBUFFER_END

            #include "Assets/SnakeRoom/Shaders/SnakeRoomPBR.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes i)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);      // V14: both eyes on Quest (single pass)
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 Ng = normalize(i.normalWS);
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, SRAlbedoUV(i.positionWS, Ng, i.uv));
                half cavity, smoothV;
                float3 N = SRDetailNormal(i.positionWS, Ng, i.uv, cavity, smoothV);
                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                float3 Ldir = normalize(_LightDir.xyz);
                half nl = (half)saturate(dot(N, Ldir));
                half3 specTint = lerp(half3(0.07, 0.07, 0.07), saturate(t.rgb * _BaseColor.rgb * 1.3), (half)_Metallic);
                half3 diffuseAlbedo = t.rgb * _BaseColor.rgb * (1.0 - 0.85 * (half)_Metallic);
                half3 c = diffuseAlbedo * (_Ambient + _Diffuse * nl) * cavity;
                float expo = lerp(6.0, 64.0, smoothV * smoothV);
                float3 H = normalize(Ldir + V);
                c += specTint * (half)(min(pow(saturate(dot(N, H)), expo) * (expo + 8.0) * 0.03, 1.5) * saturate(dot(N, Ldir) * 4.0)) * _Diffuse;
                half fres = (half)pow(1.0 - saturate(dot(N, V)), 4.0);
                c += SREnvColor(reflect(-V, N)) * lerp(specTint, half3(1, 1, 1), fres) * ((half)_EnvStrength * smoothV) * cavity;
                c *= lerp(half3(0.88, 0.95, 1.10), half3(1, 1, 1), nl);        // cool shadow side, warm lit side
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
