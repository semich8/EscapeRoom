Shader "SnakeRoom/V14Inscription"
{
    Properties { _MainTex ("Font atlas", 2D) = "black" {} [NoScaleOffset] _NoiseMap ("Noise", 2D) = "gray" {} _FaceColor ("Face", Color) = (1,1,1,1) _Tint ("What is left of the light", Color) = (0.50, 0.040, 0.030, 1) _FaceDilate ("Dilate", Float) = 0 _GradientScale ("Gradient Scale", Float) = 10 _WeightNormal ("w", Float) = 0 _WeightBold ("w", Float) = 0.5 _ScaleRatioA ("r", Float) = 1 _TextureWidth ("w", Float) = 512 _TextureHeight ("h", Float) = 512 _OutlineWidth ("o", Float) = 0 _OutlineSoftness ("s", Float) = 0 }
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
            #include "Assets/Shaders/WandLight.hlsl"
            #include "Assets/SnakeRoom/Shaders/SnakeRoomFire.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; half4 _FaceColor, _Tint; float _FaceDilate, _GradientScale, _WeightNormal, _WeightBold, _ScaleRatioA, _TextureWidth, _TextureHeight, _OutlineWidth, _OutlineSoftness;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 w = float2(i.ws.x + i.ws.z, i.ws.y); half4 n = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, w * 0.55), m = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, w * 2.6), g = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, float2(w.x * 2.2, w.y * 0.10));
                half s = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a; half e = s + (m.b - 0.5) * 0.16 + (g.r - 0.5) * 0.10;
                half body = smoothstep(0.46, 0.56, e); half soak = smoothstep(0.24, 0.52, s + (n.r - 0.5) * 0.2) * 0.45;
                half worn = 1.0 - 0.75 * smoothstep(0.50, 0.72, m.r * 0.55 + n.g * 0.5); half a = max(body * lerp(0.40, 0.93, worn), soak);
                return half4(lerp(half3(0.42, 0.14, 0.11), _Tint.rgb * (0.55 + 0.6 * g.g), body) * a, a);
            }
            ENDHLSL
        }
    }
}
