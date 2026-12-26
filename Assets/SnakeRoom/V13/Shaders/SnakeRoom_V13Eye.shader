// SnakeRoom/V13Eye: a reptile's eye on a ball: slit pupil, fibrous iris, dark rim, wet highlight. Looks along the ball's +Z. _Color is dimmed by the Basilisk script (0 = dead).
Shader "SnakeRoom/V13Eye"
{
    Properties { _Color ("Iris colour", Color) = (1, 0.8, 0.15, 1) [NoScaleOffset] _BaseMap ("Noise", 2D) = "gray" {} _Slit ("Slit width", Range(0.02, 0.4)) = 0.13 }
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
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Slit;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 o : TEXCOORD0; float3 n : TEXCOORD1; float3 ws : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.o = i.p.xyz; o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.o); float2 q = d.xy; float r = length(q) + step(d.z, 0) * 2.0;
                float ang = atan2(q.y, q.x) / 6.2831853;
                half fib = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(ang * 6.0, r * 0.35)).b;
                half fib2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(ang * 2.0 + 0.4, r * 0.8)).r;
                float slit = abs(q.x) / (_Slit * saturate(1.0 - q.y * q.y * 1.9) + 1e-3);
                half pupil = smoothstep(0.8, 1.15, slit);
                half iris = 1.0 - smoothstep(0.70, 0.92, r);
                half3 inner = lerp(_Color.rgb * half3(1.0, 1.04, 0.80), _Color.rgb * half3(0.62, 0.46, 0.10), smoothstep(0.15, 0.80, r));
                half3 c = inner * (0.30 + 1.15 * fib * fib2 * 1.6) * iris * pupil;
                c += _Color.rgb * exp(-max(slit - 1.0, 0.0) * 1.6) * pupil * iris * 0.45;
                float3 N = normalize(i.n), Vw = normalize(GetCameraPositionWS() - i.ws); float3 L = normalize(_WandLight.xyz - i.ws + 1e-4);
                c += min(_WandLightColor.rgb, 1.0) * pow(saturate(dot(N, normalize(L + Vw))), 90.0) * 0.9 + 0.25 * _Color.rgb * pow(1.0 - saturate(dot(N, Vw)), 3.0) * iris;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
