Shader "SnakeRoom/V14Painting"
{
    Properties { [NoScaleOffset] _BaseMap ("Painting (alpha = lights)", 2D) = "black" {} [NoScaleOffset] _NoiseMap ("Noise", 2D) = "gray" {} _Gain ("Brightness", Float) = 0.9 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/WandLight.hlsl"
            #include "Assets/SnakeRoom/Shaders/SnakeRoomFire.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                half _Gain;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 vo : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; float3 v = GetCameraPositionWS() - o.ws; o.vo = float3(dot(v, TransformObjectToWorldDir(float3(1, 0, 0))), v.y, length(v));
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _Time.y; float2 uv = (i.uv - 0.5) * 0.90 + 0.5; uv.x += sin(t * 0.16) * 0.030; uv.y += sin(t * 0.12 + 1.0) * 0.010; uv += clamp(i.vo.xy / max(i.vo.z, 0.5), -1, 1) * float2(-0.012, -0.008);
                float hz = 0.36; float lake = smoothstep(hz, hz - 0.03, uv.y); float dist = saturate((hz - uv.y) * 3.0);
                half2 rp = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, float2(uv.x * 1.6, uv.y * 7.0 + t * 0.16)).rg - 0.5; float shore = step(0.12, uv.y);
                float2 q = uv + float2(rp.x * 0.060, rp.y * 0.022) * lake * dist * smoothstep(0.10, 0.17, uv.y);
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, q); half3 col = c.rgb;
                half n = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, float2(uv.x * 0.55 - t * 0.030, uv.y * 1.1)).r, n2 = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, float2(uv.x * 1.1 - t * 0.052, uv.y * 2.4 + 0.4)).g;
                half cl = smoothstep(0.52, 0.80, n * 0.65 + n2 * 0.35); half moon = exp(-distance(uv * float2(1.33, 1), float2(0.36, 0.80)) * 2.6);
                col = lerp(col, half3(0.030, 0.040, 0.075) + half3(0.30, 0.30, 0.24) * moon, cl * smoothstep(0.56, 0.80, uv.y) * 0.85);
                col += half3(0.050, 0.065, 0.095) * smoothstep(0.45, 0.75, n2) * exp(-abs(uv.y - 0.385) * 26.0);      // mist on the water
                float2 cell = floor(uv * float2(90, 68)); float hs = frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5); half fl = 0.55 + 0.60 * sin(t * (1.6 + 4.5 * hs) + hs * 40.0) * step(0.35, hs);
                half warm = saturate((c.r - c.b) * 3.0); col += c.a * fl * lerp(half3(0.35, 0.40, 0.50), half3(0.95, 0.52, 0.16), warm) * 0.9;
                half glint = smoothstep(0.62, 0.85, SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, float2(uv.x * 5.0, uv.y * 22.0 - t * 0.30)).b) * exp(-pow(abs(uv.x - 0.27) / (0.03 + 0.12 * dist), 2.0)) * lake * smoothstep(0.12, 0.17, uv.y); col += half3(0.80, 0.80, 0.62) * glint; half ray = exp(-pow(abs(uv.x - 0.36 - (0.80 - uv.y) * 0.25 * sin(t * 0.35)) / 0.10, 2.0)) * smoothstep(0.36, 0.78, uv.y) * cl; col += half3(0.05, 0.06, 0.08) * ray;
                float2 e = abs(i.uv - 0.5) * 2.0; col *= 1.0 - 0.45 * pow(max(e.x, e.y), 6.0); col *= 0.93 + 0.14 * SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, i.uv * 9.0).b;      // varnish and canvas
                return half4(col * _Gain, 1);
            }
            ENDHLSL
        }
    }
}
