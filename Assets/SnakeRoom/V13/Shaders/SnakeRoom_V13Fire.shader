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
                float t = _Time.y * _Speed; float2 uv = i.uv; float y = uv.y;
                half4 n1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(uv.x * 0.45, y * 0.55 - t * 0.62) + i.seed);
                half4 n2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(uv.x * 0.9 + 0.3, y * 0.8 - t * 1.05) + i.seed.yx);
                half n = n1.r * 0.6 + n2.g * 0.4;
                float x = (uv.x - 0.5) * 2.0 + (n1.g - 0.5) * 1.1 * y + sin(t * 2.3 + i.seed.x * 20.0 + y * 3.0) * 0.12 * y;
                float width = 0.62 * pow(saturate(y * 5.0 + 0.12), 0.5) * pow(saturate(1.0 - y), 0.65);
                float body = 1.0 - abs(x) / max(width, 0.02);                                  // 1 in the middle, 0 at the edge
                float f = body + (n - 0.5) * 2.2 * _Ragged * (0.25 + y) - y * 0.32;
                half a = smoothstep(0.0, 0.75, f) * smoothstep(0.0, 0.22, y);
                half hot = smoothstep(0.45, 1.25, f + (0.30 - y) * 0.5) * smoothstep(0.02, 0.30, y);
                half3 col = lerp(_BaseColor.rgb * _Deep.rgb, _BaseColor.rgb, smoothstep(0.1, 0.7, f));
                col = lerp(col, _BaseColor.rgb * 0.55 + dot(_BaseColor.rgb, half3(0.3, 0.6, 0.1)) * 0.75, hot * _Core);
                return half4(col * (a * _Gain), 0);
            }
            ENDHLSL
        }
    }
}
