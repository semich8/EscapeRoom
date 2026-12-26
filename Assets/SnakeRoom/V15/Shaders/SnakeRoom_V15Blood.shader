// SnakeRoom/V15Blood: writing smeared on the stone by hand (texture: R paint, G soaked halo; drawn stroke by stroke for each message). Multiplies the wall, so joints and light stay visible.
Shader "SnakeRoom/V15Blood"
{
    Properties { [NoScaleOffset] _BaseMap ("R paint, G halo", 2D) = "black" {} [NoScaleOffset] _NoiseMap ("Noise", 2D) = "gray" {} _Tint ("Dried paint (what is left of the light)", Color) = (0.30, 0.022, 0.018, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor OneMinusSrcAlpha ZWrite Off Cull Off Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float2 w : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(ws); o.uv = i.uv; o.w = float2(ws.x + ws.z, ws.y); return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half2 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rg; half4 n = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, i.w * 0.8), m = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, i.w * 3.1);
                half worn = 1.0 - 0.30 * smoothstep(0.56, 0.78, n.r * 0.5 + m.g * 0.5); half paint = saturate(t.r * 2.2) * worn; half soak = saturate(t.g * 1.1) * 0.30; half a = max(paint, soak);
                half3 dry = _Tint.rgb * (0.45 + 0.9 * m.r) * lerp(1.25, 0.70, saturate(t.r * 1.2));      // thick paint is nearly black-red
                return half4(lerp(half3(0.34, 0.12, 0.10), dry, saturate(paint * 1.6)) * a, a);
            }
            ENDHLSL
        }
    }
}
