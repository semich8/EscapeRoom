Shader "SnakeRoom/V14Page"
{
    Properties { [NoScaleOffset] _BaseMap ("Parchment", 2D) = "white" {} _Min ("Page min (object xz)", Vector) = (-0.15, -0.19, 0, 0) _Max ("Page max", Vector) = (0.15, 0.19, 0, 0) _Mirror ("Mirror", Float) = 0 _Leaf ("A turning leaf: place on the page from the mesh uv", Float) = 0 _Light ("Light", Color) = (0.80, 0.74, 0.64, 1) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/WandLight.hlsl"
            #include "Assets/SnakeRoom/Shaders/SnakeRoomFire.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Min, _Max; half4 _Light; float _Mirror, _Leaf;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 os : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float2 uv : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.os = i.p.xyz; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = (i.os.xz - _Min.xy) / (_Max.xy - _Min.xy); uv.x = lerp(uv.x, 1.0 - uv.x, _Mirror); uv = lerp(uv, i.uv, _Leaf); half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb; float3 No = normalize(cross(ddy(i.os), ddx(i.os))); half side = smoothstep(0.45, 0.25, abs(No.y)) * (1.0 - _Leaf);      // the cut edge of the paper block, whatever normals the old mesh has
                float3 N = normalize(TransformObjectToWorldDir(lerp(No * sign(No.y + 1e-5), i.n * sign(dot(i.n, _WorldSpaceCameraPos - i.ws) + 1e-5), _Leaf))); half lay = 0.62 + 0.38 * step(0.4, frac(i.os.y * 520.0)); c = lerp(c, half3(0.44, 0.33, 0.19) * lay, side);
                half gut = lerp(uv.x, 1.0 - uv.x, 0.0); half gutter = 1.0 - 0.55 * exp(-lerp(min(abs(i.os.x), 1.0), i.uv.x * 0.3, _Leaf) * 55.0);
                half fall, beam; half3 l = _Light.rgb * (0.72 + 0.28 * N.y) + WandLight(i.ws, (half3)N, fall, beam) * 0.25;
                return half4(c * l * gutter, 1);
            }
            ENDHLSL
        }
    }
}
