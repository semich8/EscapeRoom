Shader "SnakeRoom/V14Hole"
{
    Properties { [NoScaleOffset] _BaseMap ("Stone", 2D) = "gray" {} [NoScaleOffset] _NoiseMap ("Noise", 2D) = "gray" {} _Radius ("Radius (m)", Float) = 0.92 }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/WandLight.hlsl"
            #include "Assets/SnakeRoom/Shaders/SnakeRoomFire.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                float _Radius;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 ce : TEXCOORD1; float3 n : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.ce = TransformObjectToWorld(float3(0, 0, 0)); o.n = TransformObjectToWorldNormal(i.n);
                float3 sc = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22)); float mn = min(sc.x, min(sc.y, sc.z)); if (dot(abs(i.n), sc) > mn * 1.5) o.cs = float4(0, 0, -10, 1);      // only the two wide sides of the thin box
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 N = normalize(i.n), q = i.ws - i.ce; q -= N * dot(q, N);
                float3 X = normalize(abs(N.y) > 0.7 ? cross(N, float3(0, 0, 1)) : cross(float3(0, 1, 0), N)), Y = cross(N, X);
                float2 p = float2(dot(q, X), dot(q, Y)); float r = length(p); float ang = atan2(p.y, p.x) / 6.2831853;
                float seed = frac(dot(i.ce, float3(0.37, 0.71, 0.53)));
                half e1 = SAMPLE_TEXTURE2D_LOD(_NoiseMap, sampler_NoiseMap, p * 0.42 + seed, 0).r, e2 = SAMPLE_TEXTURE2D_LOD(_NoiseMap, sampler_NoiseMap, p * 1.7 + seed, 0).a;
                float rim = _Radius + (e1 - 0.5) * 0.42 + (e2 - 0.4) * 0.12;
                clip(rim - r);
                // the ray goes on inside a rough stone pipe
                float3 D = normalize(i.ws - GetCameraPositionWS()); float2 d = float2(dot(D, X), dot(D, Y)); float dz = max(-dot(D, N), 0.02);
                float R = rim * 1.04; float a = dot(d, d) + 1e-5, b = dot(p, d), c = r * r - R * R; float t = (-b + sqrt(max(b * b - a * c, 0))) / a; float z = min(t * dz, 6.0);
                float2 h = p + d * t; float ha = atan2(h.y, h.x) / 6.2831853;
                float2 uv = float2(ha * 4.0, z * 0.45 + seed); float2 g = float2(ddx(p.x) + ddy(p.x), ddx(p.y) + ddy(p.y));
                half3 st = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv, 2.5 + z).rgb; half cv = SAMPLE_TEXTURE2D_LOD(_NoiseMap, sampler_NoiseMap, float2(ha * 3.0, z * 0.8), 1).a;
                float3 inW = -(X * h.x + Y * h.y) / R; float3 hp = i.ce + X * h.x + Y * h.y - N * z;
                half fall, beam; half3 l = WandLight(hp, (half3)normalize(inW + N * 0.4), fall, beam) * 0.8 + SRFireLight(hp, (half3)normalize(inW + N * 0.7)) * 0.8 + unity_SHAr.www * 0.8;
                half depth = exp(-z * 1.15); half lip = smoothstep(0.16, 0.0, rim - r);
                half3 col = st * (0.35 + 0.8 * cv) * l * 0.45 * depth * (0.55 + 0.45 * saturate(z * 3.0));
                col = lerp(col, st * l * 0.35, lip * 0.6);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
