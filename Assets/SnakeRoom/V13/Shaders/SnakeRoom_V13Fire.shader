// SnakeRoom/V13Fire: one upright quad = one tongue of fire that turns to the player. Layered noise climbs through a teardrop shape; the colour runs from a pale
// hot core over the tint to a deep, dark edge. Additive, one texture, two reads. The quad's pivot is its bottom; x -0.5..0.5, y 0..1.
Shader "SnakeRoom/V13Fire"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Noise", 2D) = "gray" {}
        _BaseColor ("Flame colour", Color) = (1, 0.45, 0.1, 1)
        _Deep ("Edge colour (multiplied with the flame colour)", Color) = (0.5, 0.35, 0.3, 1)
        _Tip ("Hot colour", Color) = (1, 0.85, 0.35, 1)
        _Cover ("How much it covers", Range(0, 1)) = 0.45
        _Hide ("Nearly invisible before the first Lumos", Range(0, 1)) = 1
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
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); float _SRDark;
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Deep, _Tip;
                half _Core, _Gain, _Speed, _Ragged, _Billboard, _Cover, _Hide;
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
                // V15: a body of burning gas: a slow swirl bends it, two layers of noise climbing at different speeds tear its edge into tongues, loose licks break off at the tip.
                // Crisp outer edge, dark translucent rim, saturated middle, small pale core close to the fuel. Partly covering, not only adding light, so it reads as fire on a bright wall.
                float t = _Time.y * _Speed; float2 uv = i.uv; float y = uv.y;
                half4 w = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(uv.x * 0.22, y * 0.25 - t * 0.30) + i.seed);
                float x = (uv.x - 0.5) * 2.0 + (w.r - 0.5) * 1.25 * y + sin(t * 2.3 + i.seed.x * 20.0 + y * 3.2) * 0.09 * y;
                float2 q = float2(x * 0.5, y) + (w.gb - 0.5) * 0.16;
                half n1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, q * float2(0.75, 0.42) + float2(0.0, -t * 0.72) + i.seed.yx).r;
                half n2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, q * float2(1.75, 0.85) + float2(0.37, -t * 1.35) + i.seed).g;
                half n3 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, q * float2(3.9, 1.9) + float2(0.11, -t * 2.1) + i.seed).b;
                half n = n1 * 0.50 + n2 * 0.33 + n3 * 0.17;
                float hw = 0.66 * pow(saturate(1.0 - y * 0.96), 0.85) * smoothstep(-0.10, 0.16, y);
                float d = 1.0 - abs(x) / max(hw, 0.03); d = max(d, -1.6);
                d = d * 0.72 - y * 0.42 + 0.10 + (n - 0.5) * 4.2 * _Ragged * (0.30 + 1.0 * y);
                half rim = smoothstep(0.0, 0.08, uv.x) * smoothstep(1.0, 0.92, uv.x) * smoothstep(1.0, 0.84, y) * smoothstep(0.0, 0.07, y);
                half a = smoothstep(0.0, 0.42, d) * rim;
                half heat = saturate(d * 1.05 - y * 0.34 + 0.10 + (n2 - 0.5) * 0.7);
                half3 deep = _BaseColor.rgb * _Deep.rgb;
                half3 mids = _BaseColor.rgb, lite = lerp(_BaseColor.rgb, _Tip.rgb, 0.75);
                half3 col = lerp(deep * 0.30, mids * 0.95, smoothstep(0.05, 0.42, heat)); col = lerp(col, lite * 1.15, smoothstep(0.40, 0.78, heat)); col = lerp(col, _Tip.rgb * 0.45 + 0.75, smoothstep(0.80, 1.10, heat) * _Core);
                col *= 0.62 + 0.75 * smoothstep(0.36, 0.64, n2 * 0.6 + n3 * 0.4);
                half dim = lerp(1.0, 0.035, saturate(_SRDark) * _Hide); 
                return half4(col * (a * _Gain * dim), a * _Cover * dim * smoothstep(0.0, 0.45, heat + 0.2));
            }
            ENDHLSL
        }
    }
}
