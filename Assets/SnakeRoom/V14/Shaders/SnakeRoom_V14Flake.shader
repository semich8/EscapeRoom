// SnakeRoom/V14Flake: a snowflake drawn in ink that begins to shine. _Color is written by the book script (its brightness = how far the writing has appeared).
Shader "SnakeRoom/V14Flake"
{
    Properties { [NoScaleOffset] _BaseMap ("R line, G glow", 2D) = "black" {} [HDR] _Color ("Shine", Color) = (0.35, 0.75, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+2" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb; half k = saturate(max(_Color.r, max(_Color.g, _Color.b)) * 1.5); float r = length(i.uv - 0.5) * 2.0;
                half pulse = 0.75 + 0.25 * sin(_Time.y * 1.6 - r * 5.0); half a = saturate(t.r * 0.95 + t.g * 0.35) * k;
                half3 ink = half3(0.030, 0.105, 0.190); half3 c = ink * a + half3(0.10, 0.34, 0.50) * (t.r * 0.9 + t.g * 0.30) * pulse * k;
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
