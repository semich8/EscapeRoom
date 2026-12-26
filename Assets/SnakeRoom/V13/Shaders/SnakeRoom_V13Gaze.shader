// SnakeRoom/V13Gaze: the Basilisk's gaze, drawn on the same two lines as before (LineRenderer: u = along the beam, v = across). A narrow luminous core,
// a soft glow round it, thin veins of light that travel away from the eye and drifting motes; the full width stays faintly visible, because all of it is dangerous.
Shader "SnakeRoom/V13Gaze"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Noise", 2D) = "gray" {}
        _Color ("Glow colour", Color) = (0.55, 0.85, 0.10, 1)
        _CoreColor ("Core colour", Color) = (1.0, 0.93, 0.55, 1)
        _Gain ("Brightness", Range(0, 12)) = 5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+6" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _CoreColor;
                half _Gain;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; o.c = i.c; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float u = i.uv.x, t = _Time.y; float y = (i.uv.y - 0.5) * 2.0;
                half4 n = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(u * 2.6 - t * 0.55, i.uv.y * 0.35 + t * 0.03));
                half4 m = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(u * 7.0 - t * 1.1, i.uv.y * 0.8 - t * 0.06));
                float yy = y + (n.r - 0.5) * 0.20 * saturate(u * 6.0);                          // the core wavers a little, like something alive
                float cw = lerp(0.17, 0.055, saturate(u * 3.0));                               // the line widens with distance; the core does not
                float core = exp(-yy * yy / (cw * cw));
                float glow = exp(-abs(yy) / (cw * 2.6));
                float veil = saturate(1.0 - y * y); veil *= veil;
                float veins = smoothstep(0.60, 0.92, n.g + 0.25 * m.r) * veil;
                float motes = smoothstep(0.93, 1.0, m.a) * step(0.66, n.b) * veil;
                half pulse = 0.88 + 0.12 * sin(t * 5.0 - u * 22.0);
                float ends = smoothstep(0.0, 0.015, u) * (1.0 - smoothstep(0.80, 1.0, u) * 0.65);
                half3 col = _CoreColor.rgb * (core * 1.15 * pulse) + _Color.rgb * (glow * veil * 0.38 + veil * 0.025 + veins * 0.22 + motes * 0.6);
                return half4(col * i.c.rgb * (i.c.a * _Gain * ends), 0);
            }
            ENDHLSL
        }
    }
}
