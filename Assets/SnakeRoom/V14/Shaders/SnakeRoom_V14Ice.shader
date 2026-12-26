Shader "SnakeRoom/V14Ice"
{
    Properties { [NoScaleOffset] _BaseMap ("Ice maps", 2D) = "gray" {} [NoScaleOffset] _EnvCube ("Reflection", Cube) = "black" {} _Melt ("Melt", Range(0, 1)) = 0 _Light ("Light", Color) = (0.56, 0.66, 0.76, 1) _Tile ("Pictures per metre", Float) = 3.2 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/WandLight.hlsl"
            #include "Assets/SnakeRoom/Shaders/SnakeRoomFire.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURECUBE(_EnvCube); SAMPLER(sampler_EnvCube);
            CBUFFER_START(UnityPerMaterial)
                half4 _Light; float _Tile; half _Melt;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 os : TEXCOORD2; float3 on : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = i.p.xyz; o.os = p; o.on = i.n; p.xz *= 1.0 + 0.30 * _Melt * saturate(0.3 - p.y * 2.0); p += i.n * (sin(p.y * 40.0 - _Time.y * 5.0) * 0.012 * saturate(_Melt * 4.0));
                o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 V0 = normalize(GetCameraPositionWS() - i.ws), N = normalize(i.n); float3 a = abs(i.on); float3 w = i.ws;
                float2 uv = ((a.y > a.x && a.y > a.z) ? w.xz : (a.x > a.z ? w.zy : w.xy)) * _Tile; float2 sh = ((a.y > a.x && a.y > a.z) ? V0.xz : (a.x > a.z ? V0.zy : V0.xy)) * _Tile;
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv), b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * 0.8 - sh * 0.05 + 0.31), f = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * 3.3);
                N = normalize(N + float3(t.a - 0.5, f.a - 0.5, t.g - 0.5) * lerp(0.55, 0.15, _Melt)); half nv = saturate(dot(N, V0)); half fr = pow(1.0 - nv, 3.0);
                half frost = saturate(smoothstep(0.05, 1.15, t.b * 0.6 + f.b * 0.5) * 0.9 + fr * 0.5) * (1.0 - _Melt);
                half crack = smoothstep(0.25, 0.9, t.r), deep = smoothstep(0.25, 0.9, b.r);
                half fall, beam; half3 wand = WandLight(i.ws, (half3)N, fall, beam); half3 l = _Light.rgb * (0.55 + 0.45 * N.y) + wand * 0.6;
                half3 col = lerp(half3(0.20, 0.52, 0.78), half3(0.55, 0.86, 1.05), b.g) * l; col += half3(0.60, 0.88, 1.05) * l * deep * 0.8; col = lerp(col, half3(0.92, 1.08, 1.18) * l, saturate(frost * 0.85 + crack * 0.8));
                half3 e = SAMPLE_TEXTURECUBE_LOD(_EnvCube, sampler_EnvCube, reflect(-V0, N), 1.5).rgb; col += e * l * (0.25 + 1.5 * fr); half3 H = normalize(half3(0.3, 0.8, -0.5) + V0); col += _Light.rgb * pow(saturate(dot(N, H)), 60.0) * 1.3;
                return half4(col, saturate(0.26 + 0.42 * frost + 0.6 * fr + 0.28 * crack + 0.10 * b.g) * lerp(1.0, 0.66, _Melt));
            }
            ENDHLSL
        }
    }
}
