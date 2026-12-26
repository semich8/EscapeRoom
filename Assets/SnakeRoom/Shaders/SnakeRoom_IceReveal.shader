// SnakeRoom/IceReveal (stage 17, new look in V13): the ice spreads as a ROUND wave from the spot that was hit (_Center, world), crystals first. The finished ice has depth without
// any real thickness: cracks on top, the same cracks lower down (parallax), milky clouds deeper still, frost on the banks, one soft highlight. One transparent draw, four reads.
// _BaseMap (Resources/V13_ice): R cracks, G clouds, B fine frost, A soft noise.
Shader "SnakeRoom/IceReveal"
{
    Properties
    {
        _BaseMap ("Ice maps (R cracks, G clouds, B frost, A noise)", 2D) = "gray" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Center ("Centre of the wave (world xyz)", Vector) = (0, 0, 0, 0)
        _Radius ("Radius of the wave (m)", Float) = 0
        _Soft ("Softness of the edge (m)", Float) = 0.5
        _BoxMin ("Channel min (world xz)", Vector) = (-1000, -1000, 0, 0)
        _BoxMax ("Channel max (world xz)", Vector) = (1000, 1000, 0, 0)
        _Light ("Brightness of the place", Range(0, 2)) = 0.40
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/WandLight.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float4 _Center, _BoxMin, _BoxMax;
                float _Radius, _Soft;
                half _Light;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes i)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.positionWS.xz, uv = p / 1.9;
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                float2 down = -V.xz / max(V.y, 0.28) * 0.75 / 1.9;                              // one metre deeper = this far along the picture
                half4 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                half4 b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv + down * 0.055 + 0.003);
                half4 d = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, (uv + down * 0.20) * 0.8 + 0.37);
                half4 f = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * 3.1 + 0.11);
                a.r = smoothstep(0.35, 0.95, a.r); b.r = smoothstep(0.35, 0.95, b.r); d.r = smoothstep(0.35, 0.95, d.r);      // thin, sharp cracks
                float3 N = normalize(i.normalWS * (i.normalWS.y < 0 ? -1 : 1) + float3((a.a - 0.5) * 0.22 + (f.a - 0.5) * 0.10, 0, (a.g - 0.5) * 0.18 + (f.b - 0.5) * 0.08));

                half3 deep = half3(0.030, 0.105, 0.135), body = half3(0.165, 0.315, 0.365), milk = half3(0.50, 0.63, 0.67);
                half3 c = lerp(deep, body, smoothstep(0.20, 0.75, d.g));
                c = lerp(c, milk, smoothstep(0.55, 1.0, b.g) * 0.20);
                c += half3(0.16, 0.22, 0.24) * d.r * 0.7;                                       // cracks far below
                c = lerp(c, half3(0.60, 0.72, 0.75), b.r * 0.26);                                // the crack's side wall
                c = lerp(c, half3(0.80, 0.88, 0.90), a.r * 0.55);                                // the crack at the surface
                c = lerp(c, half3(0.74, 0.82, 0.84), smoothstep(0.70, 1.1, a.b * 0.6 + f.b * 0.4 + (a.g - 0.5) * 0.7) * 0.26);     // powdery frost
                // the banks: thick white rime that runs a little way onto the floor
                float2 e2 = min(p - _BoxMin.xy, _BoxMax.xy - p); float bank = e2.x;               // < 0 = already on the floor
                half rime = smoothstep(0.24, -0.02, bank + (a.b - 0.5) * 0.30 + (f.b - 0.5) * 0.12);
                c = lerp(c, half3(0.78, 0.85, 0.88) * (0.72 + 0.4 * f.b), rime * 0.85);
                half edge = saturate((bank + 0.17 + (f.b - 0.5) * 0.16 + (a.a - 0.5) * 0.14) * 11.0);
                c *= _Light * _BaseColor.rgb;

                half fres = 0.04 + 0.60 * pow(1.0 - saturate(dot(N, V)), 5.0);
                c = lerp(c, half3(0.30, 0.38, 0.50) * _Light, fres * (1.0 - rime * 0.7));
                float3 H = normalize(normalize(float3(0.25, 0.55, -0.80)) + V);                  // the moonlit windows
                c += half3(0.55, 0.68, 0.90) * pow(saturate(dot(N, H)), 70.0) * 0.55 * _Light;
                float3 H2 = normalize(normalize(float3(-0.45, 0.85, 0.20)) + V);                 // the candles
                c += half3(1.0, 0.62, 0.28) * pow(saturate(dot(N, H2)), 110.0) * 0.40 * _Light;
                half fall, beam; half3 w = WandLight(i.positionWS, (half3)N, fall, beam); c += w * milk * 0.25;

                // the wave: needles of ice run ahead, white frost follows, then it clears
                float dist = distance(p, _Center.xz);
                float2 dir = (p - _Center.xz) / max(dist, 1e-3); half needles = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(atan2(dir.y, dir.x) * 2.2, dist * 0.10)).b;
                float t = (_Radius - dist + (needles - 0.55) * _Soft * 2.6 + (a.b - 0.5) * _Soft * 0.8) / max(_Soft, 0.01) ;
                half on = saturate(t);
                half fresh = saturate(1.0 - (t - 1.0) * 1.1) * on;
                c = lerp(c, half3(0.86, 0.94, 0.98) * _Light * 1.25, fresh * 0.60);
                half alpha = on * edge * lerp(0.95, 1.0, rime);
                return half4(c, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
