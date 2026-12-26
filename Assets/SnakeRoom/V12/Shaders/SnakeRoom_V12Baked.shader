// SnakeRoom/V12Baked: lobby, library corridor, abyss, treasure room and the book cage. Scanned colour + normal + mask (R occlusion, G roughness),
// lit by the room's baked light volume (SRVolume.hlsl) and by the wand. No real-time lights, no shadow maps, one pass.
Shader "SnakeRoom/V12Baked"
{
    Properties
    {
        _BaseMap ("Colour", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _Color ("Unused (other scripts read it)", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _NormalMap ("Normal (linear RGB)", 2D) = "bump" {}
        [NoScaleOffset] _MaskMap ("R occlusion, G roughness", 2D) = "white" {}
        _Mode ("0 world planar, 1 mesh UV, 2 object planar (moving things)", Float) = 0
        _Tile ("Metres per tile (planar)", Float) = 2
        _Bump ("Normal strength", Range(0, 3)) = 1
        _RoughMul ("Roughness multiplier", Range(0, 2)) = 1
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Ambient ("Ambient", Range(0, 3)) = 1
        _Diffuse ("Baked light", Range(0, 3)) = 1
        _AmbCol ("Ambient colour", Color) = (0.05, 0.06, 0.085, 1)
        _Macro ("Large scale variation", Range(0, 1)) = 0.5
        _Grime ("Damp and dirt near the floor", Range(0, 1)) = 0
        _FloorY ("Floor height (world)", Float) = -100
        _Pit ("Fade into the abyss below the floor", Range(0, 1)) = 0
        _UseVC ("Vertex colour", Range(0, 1)) = 0
        _Emit ("Glow", Color) = (0, 0, 0, 0)
        [NoScaleOffset] _VolCol ("Light volume", 3D) = "gray" {}
        [NoScaleOffset] _VolDir ("Light volume direction, occlusion", 3D) = "gray" {}
        _VolMin ("Volume min", Vector) = (0, 0, 0, 0)
        _VolInv ("Volume 1/size", Vector) = (1, 1, 1, 0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap); TEXTURE2D(_MaskMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _AmbCol, _Emit;
                float4 _VolMin, _VolInv;
                float _Mode, _Tile, _FloorY;
                half _Bump, _RoughMul, _Metallic, _Ambient, _Diffuse, _Macro, _Grime, _Pit, _UseVC, _Cull;
            CBUFFER_END
            #include "Assets/SnakeRoom/V12/Shaders/SRVolume.hlsl"
            #include "Assets/Shaders/WandLight.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float3 planar : TEXCOORD3; float3 planarN : TEXCOORD4; half3 color : COLOR; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.color = lerp(half3(1, 1, 1), i.color.rgb, _UseVC);
                float3 s = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
                bool obj = _Mode > 1.5;
                o.planar = obj ? i.positionOS.xyz * s : o.positionWS;
                o.planarN = obj ? i.normalOS : o.normalWS;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 Ng = normalize(i.normalWS);
                float2 uv = i.uv;
                if (_Mode < 0.5 || _Mode > 1.5)
                {
                    float3 a = abs(i.planarN);
                    uv = (a.y > a.x && a.y > a.z) ? i.planar.xz : (a.x > a.z ? i.planar.zy : i.planar.xy);
                    uv /= max(_Tile, 0.05);
                }
                half3 alb = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb * i.color;
                half3 tn = SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, uv).rgb * 2.0 - 1.0;
                half2 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, uv).rg;
                // tangent frame from the uv itself: right for every mode, no tangents needed
                float3 dp1 = ddx(i.positionWS), dp2 = ddy(i.positionWS);
                float2 du1 = ddx(uv), du2 = ddy(uv);
                float3 p2 = cross(dp2, Ng), p1 = cross(Ng, dp1);
                float3 T = p2 * du1.x + p1 * du2.x, B = p2 * du1.y + p1 * du2.y;
                float inv = rsqrt(max(max(dot(T, T), dot(B, B)), 1e-12));
                float3 N = normalize(Ng + (T * tn.x + B * tn.y) * (inv * _Bump));
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);

                // break the repeat: the same picture, very large and very blurred, as light and dark patches
                half big = dot(SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, uv * 0.17 + 0.31, 3.0).rgb, half3(0.33, 0.34, 0.33));
                alb *= lerp(1.0, saturate(big * 2.2 + 0.35) * 1.1, _Macro);
                half rough = saturate(mask.g * _RoughMul);
                float h = i.positionWS.y - _FloorY;
                half damp = _Grime * saturate(1.0 - h / (0.35 + big * 2.2)) * saturate(1.2 - Ng.y);
                alb *= lerp(half3(1, 1, 1), half3(0.42, 0.46, 0.40), damp);
                rough = lerp(rough, rough * 0.6, damp);

                half3 irr, L; half d, ao;
                half3 lit = SRVolLight(i.positionWS, Ng, N, irr, L, d, ao) * _Diffuse;
                ao *= lerp(1.0, mask.r, 0.85);
                half3 amb = _AmbCol.rgb * _Ambient * (0.65 + 0.35 * N.y);
                half fall, beam;
                half3 wand = WandLight(i.positionWS, (half3)N, fall, beam);

                half3 f0 = lerp(half3(0.04, 0.04, 0.04), alb, _Metallic);
                half3 c = alb * (1.0 - 0.9 * _Metallic) * (lit * lerp(0.55, 1.0, ao) + amb * ao + wand);

                // highlight of the main baked light
                half nv = saturate(dot(N, V));
                half a2 = max(rough * rough, 0.03); a2 *= a2;
                float3 H = normalize(L + V);
                half nh = saturate(dot(N, H));
                half den = nh * nh * (a2 - 1.0) + 1.0;
                half spec = min(a2 / (4.0 * den * den + 1e-4) , 6.0) * saturate(dot(N, L));
                half fres = pow(1.0 - nv, 5.0) * (1.0 - rough);
                half3 F = f0 + (1.0 - f0) * fres;
                c += F * irr * (spec * d * _Diffuse);
                // reflection: the light volume itself, looked up where the mirror ray goes
                float3 R = reflect(-V, N);
                half3 env = SRVolColor(i.positionWS + R * 1.1 + Ng * 0.1) * _Diffuse + _AmbCol.rgb * _Ambient * (R.y * 0.8 + 1.3);
                c += F * env * ((1.0 - rough * 0.75) * lerp(0.6, 1.3, _Metallic) * ao);
                c += F * wand * 0.6 * (1.0 - rough);

                half pit = _Pit * saturate((-h - 0.2) / 3.1);
                c = lerp(c, half3(0.001, 0.007, 0.008), pit * 0.82);
                c = 1.0 - exp(-c * 1.35);          // soft shoulder: candle light never burns out to flat orange
                return half4(c + _Emit.rgb * _Emit.a, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _AmbCol, _Emit;
                float4 _VolMin, _VolInv;
                float _Mode, _Tile, _FloorY;
                half _Bump, _RoughMul, _Metallic, _Ambient, _Diffuse, _Macro, _Grime, _Pit, _UseVC, _Cull;
            CBUFFER_END
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); return o; }
            half frag(V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
    }
}
