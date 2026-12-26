Shader "SnakeRoom/V14Motes"
{
    Properties { _Color ("Colour", Color) = (1, 0.6, 0.2, 1) _Area ("Start box (m)", Vector) = (0.3, 0.1, 0.3, 0) _Move ("Rise, spread, gravity, swirl", Vector) = (0.8, 0.2, 0, 0.1) _Size ("Size start, end, stretch, softness", Vector) = (0.012, 0.004, 1, 2) _Life ("Seconds", Float) = 1.6 _T0 ("Burst start (0 = always)", Float) = 0 _Level ("Level", Range(0, 1)) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+8" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/WandLight.hlsl"
            #include "Assets/SnakeRoom/Shaders/SnakeRoomFire.hlsl"
            
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float4 _Area, _Move, _Size; float _Life, _T0; half _Level;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float3 r : NORMAL; float2 s : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float cyc = _Time.y / (_Life * (0.7 + 0.6 * i.s.x)) + i.s.y * 17.0; float t = _T0 > 0.0 ? saturate((_Time.y - _T0) / (_Life * (0.5 + 0.5 * i.s.x))) : frac(cyc); float k = _T0 > 0.0 ? 1.0 : floor(cyc);
                float3 r2 = frac(sin(float3(k, k + 3.1, k + 7.7) * 12.9 + i.r * 57.0) * 437.5) * 2.0 - 1.0; float3 st = lerp(r2, i.r, step(0.5, _T0)); float T = t * _Life;
                float3 p = TransformObjectToWorld(st * _Area.xyz); float ez = _T0 > 0.0 ? 1.0 - (1.0 - t) * (1.0 - t) : t;
                p += normalize(i.r + 1e-3) * (_Move.y * ez) + float3(0, 1, 0) * (_Move.x * T + 0.5 * _Move.z * T * T); p.xz += float2(sin(T * 5.0 + i.s.x * 30.0), cos(T * 4.3 + i.s.y * 30.0)) * _Move.w * t;
                float sz = lerp(_Size.x, _Size.y, t) * (0.6 + 0.8 * i.s.y) * step(t, 0.999); float3 rt = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float2 co = i.uv - 0.5; p += rt * (co.x * sz) + up * (co.y * sz * _Size.z); o.cs = TransformWorldToHClip(p); o.uv = co * 2.0;
                half fade = saturate(t * 8.0) * (1.0 - t) * (0.6 + 0.4 * sin(_Time.y * 21.0 + i.s.x * 40.0)); o.c = _Color * (fade * _Level);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half d = saturate(1.0 - dot(i.uv, i.uv)); half b = pow(d, _Size.w); return half4(i.c.rgb * b, 0);
            }
            ENDHLSL
        }
    }
}
