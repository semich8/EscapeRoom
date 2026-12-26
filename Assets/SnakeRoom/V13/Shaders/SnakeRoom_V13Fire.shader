// SnakeRoom/V13Fire: one upright quad = one tongue of fire that turns to the player. Layered noise climbs through a teardrop shape; the colour runs from a pale
// hot core over the tint to a deep, dark edge. Additive, one texture, two reads. The quad's pivot is its bottom; x -0.5..0.5, y 0..1.
Shader "SnakeRoom/V13Fire"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Noise", 2D) = "gray" {}
        _BaseColor ("Flame colour", Color) = (1, 0.45, 0.1, 1)
        _Deep ("Edge colour (multiplied with the flame colour)", Color) = (0.5, 0.35, 0.3, 1)
        _Core ("Hot core", Range(0, 2)) = 0.8
        _Gain ("Brightness", Range(0, 4)) = 1.1
        _Speed ("Speed", Range(0, 4)) = 1.1
        _Ragged ("Raggedness", Range(0, 1)) = 0.6
        _Billboard ("Turn to the player", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+5" "RenderPipeline" = "UniversalPipeline" "DisableBatching" = "True" }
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
                half4 _BaseColor, _Deep;
                half _Core, _Gain, _Speed, _Ragged, _Billboard;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float2 seed : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 org = TransformObjectToWorld(float3(0, 0, 0));
                float3 up = TransformObjectToWorldDir(float3(0, 1, 0), false);
                float w = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float3 cam = GetCameraPositionWS() - org; 
                float3 side = normalize(cross(float3(0, 1, 0), cam + float3(1e-4, 0, 0)));
                float3 ws = org + up * i.p.y + side * (i.p.x * w);
                ws = lerp(TransformObjectToWorld(i.p.xyz), ws, _Billboard);
                o.cs = TransformWorldToHClip(ws); o.uv = i.uv; o.seed = frac(org.xz * 3.71 + org.y * 1.37);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // V14: the flame is bent by a slow swirl, then torn by a fast one; separate licks leave the tip; three colours by heat
                float t = _Time.y * _Speed; float2 uv = i.uv; float y = uv.y;
                half4 w = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(uv.x * 0.30, y * 0.34 - t * 0.33) + i.seed);
                float2 bend = (w.rg - 0.5) * float2(0.95, 0.35) * smoothstep(0.02, 0.8, y);
                half4 n1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, (uv + bend * 0.45) * float2(0.95, 0.60) + float2(0.0, -t * 0.85) + i.seed.yx);
                half4 n2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, (uv + bend * 0.7) * float2(2.1, 1.05) + float2(0.3, -t * 1.55) + i.seed);
                half n = n1.r * 0.62 + n2.g * 0.38;
                float x = (uv.x - 0.5) * 2.0 + bend.x * 1.15 + sin(t * 2.1 + i.seed.x * 20.0 + y * 4.0) * 0.10 * y;
                float width = 0.60 * pow(saturate(y * 6.0 + 0.15), 0.5) * pow(saturate(1.0 - y), 0.72);
                float body = 1.0 - abs(x) / max(width, 0.02);
                float f = body * 1.05 + (n - 0.52) * 3.4 * _Ragged * (0.22 + 1.15 * y) - y * 0.30;
                half rim = smoothstep(0.0, 0.10, uv.x) * smoothstep(1.0, 0.90, uv.x) * smoothstep(1.0, 0.86, y);
                half a = smoothstep(0.02, 0.50, f) * smoothstep(0.0, 0.16, y) * rim;
                half heat = saturate(f * 0.62 + (0.42 - y) * 0.55 + (n2.r - 0.5) * 0.5);
                half3 deep = _BaseColor.rgb * _Deep.rgb, hotc = lerp(_BaseColor.rgb, half3(0.95, 1.0, 0.70), 0.50);
                half3 col = lerp(deep * 0.35, _BaseColor.rgb, smoothstep(0.18, 0.80, heat)); col = lerp(col, hotc, smoothstep(0.72, 1.25, heat) * _Core);
                half vein = 0.34 + 0.80 * smoothstep(0.34, 0.68, n1.g * 0.6 + n2.r * 0.4);      // darker folds between the licks
                return half4(col * (a * vein * _Gain), 0);
            }
            ENDHLSL
        }
    }
}
