// SnakeRoom/V13Artifact: the interactive objects (shield, stand, cage, crystals, wheel, key, books). One pass, no real-time lights.
// = V12Baked (baked light volume + wand) plus: an engraving map (RG normal, B enamel, A cavity), vertex colour as the metal's colour, a small blurred
// reflection cube so metal reads as metal, gem parts (vertex alpha 0 = gemstone that glows from inside), and the chamber's own fire lights.
Shader "SnakeRoom/V13Artifact"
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
        _SelfLight ("Self light (old scripts set it)", Color) = (0, 0, 0, 0)
        [NoScaleOffset] _EngraveMap ("Engraving: RG normal, B enamel, A cavity", 2D) = "bump" {}
        _Engrave ("Engraving strength", Range(0, 3)) = 0
        _EnamelColor ("Enamel colour", Color) = (0.02, 0.16, 0.09, 1)
        _MapMode ("Detail map: 0 = scan normal + mask, 1 = V13 metal (RG normal, B wear, A cavity)", Float) = 0
        [NoScaleOffset] _EnvCube ("Reflection", Cube) = "black" {}
        _Env ("Reflection strength", Range(0, 4)) = 1
        _GemGlow ("Gem glow", Range(0, 6)) = 1
        _Chamber ("Chamber: dim until Lumos, lit by its fires", Range(0, 1)) = 0
        _FadeDuration ("Unused", Float) = 0
        _FadeDistance ("Unused", Vector) = (1000, 1001, 0, 0)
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
            TEXTURE2D(_NormalMap); TEXTURE2D(_MaskMap); TEXTURE2D(_EngraveMap); SAMPLER(sampler_EngraveMap);
            TEXTURECUBE(_EnvCube); SAMPLER(sampler_EnvCube);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _AmbCol, _Emit;
                float4 _VolMin, _VolInv;
                float _Mode, _Tile, _FloorY;
                half4 _EnamelColor, _SelfLight, _Color;
                float4 _FadeDistance;
                half _Engrave, _MapMode, _Env, _GemGlow, _Chamber, _FadeDuration;
                half _Bump, _RoughMul, _Metallic, _Ambient, _Diffuse, _Macro, _Grime, _Pit, _UseVC, _Cull;
            CBUFFER_END
            #include "Assets/SnakeRoom/V12/Shaders/SRVolume.hlsl"
            #include "Assets/Shaders/WandLight.hlsl"
            #include "Assets/SnakeRoom/Shaders/SnakeRoomFire.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float3 planar : TEXCOORD3; float3 planarN : TEXCOORD4; half4 color : COLOR; float2 uv1 : TEXCOORD5; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.color = lerp(half4(1, 1, 1, 1), i.color, _UseVC);
                o.uv1 = i.uv;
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
                half3 alb = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb * i.color.rgb;
                half gem = 1.0 - i.color.a; half3 gemAlb = _BaseColor.rgb * i.color.rgb;
                half4 tn4 = SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, uv);
                half3 tn = tn4.rgb * 2.0 - 1.0;
                half2 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, uv).rg;
                if (_MapMode > 0.5)
                {
                    mask = half2(tn4.a, 0.30 + 0.55 * tn4.b);                                   // worn metal: bright on the ridges, dark in the hollows
                    alb *= lerp(half3(1, 1, 1), half3(0.46, 0.43, 0.40), saturate(tn4.b * 1.5 - 0.55) * 0.7) * lerp(0.35, 1.0, tn4.a);
                }
                // tangent frame from the uv itself: right for every mode, no tangents needed
                float3 dp1 = ddx(i.positionWS), dp2 = ddy(i.positionWS);
                float2 du1 = ddx(uv), du2 = ddy(uv);
                float3 p2 = cross(dp2, Ng), p1 = cross(Ng, dp1);
                float3 T = p2 * du1.x + p1 * du2.x, B = p2 * du1.y + p1 * du2.y;
                float inv = rsqrt(max(max(dot(T, T), dot(B, B)), 1e-12));
                float3 N = normalize(Ng + (T * tn.x + B * tn.y) * (inv * _Bump));
                if (gem > 0.5) N = normalize(cross(dp2, dp1)) * sign(dot(cross(dp2, dp1), Ng) + 1e-5);      // cut stone: perfectly flat, hard facets
                half enamel = 0;
                if (_Engrave > 0.001)
                {
                    half4 eg = SAMPLE_TEXTURE2D(_EngraveMap, sampler_EngraveMap, i.uv1);
                    float2 e1 = ddx(i.uv1), e2 = ddy(i.uv1);
                    float3 ET = p2 * e1.x + p1 * e2.x, EB = p2 * e1.y + p1 * e2.y;
                    float ei = rsqrt(max(max(dot(ET, ET), dot(EB, EB)), 1e-12));
                    half2 en = eg.rg * 2.0 - 1.0;
                    N = normalize(N + (ET * en.x + EB * en.y) * (ei * _Engrave));
                    enamel = eg.b * _EnamelColor.a;
                    alb = lerp(alb * lerp(0.22, 1.15, eg.a), _EnamelColor.rgb * lerp(0.45, 1.1, eg.a) * (0.6 + 0.6 * tn4.b), enamel);
                    mask.r *= lerp(0.35, 1.0, eg.a);
                    mask.g = lerp(mask.g, 0.34, enamel);
                }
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
                half open = (1.0 - 0.97 * _Chamber * (half)saturate(_SRDark)) * lerp(1.0, lerp(0.05, 1.0, saturate(max(_WandLightColor.r, max(_WandLightColor.g, _WandLightColor.b)) * 1.5)), _Chamber);     // the chamber's dark start
                lit *= open; irr *= open;
                ao *= lerp(1.0, mask.r, 0.85);
                half3 amb = _AmbCol.rgb * _Ambient * (0.65 + 0.35 * N.y) * open;
                half fall, beam;
                half3 wand = WandLight(i.positionWS, (half3)N, fall, beam);
                half3 fire = _Chamber > 0.5 ? SRFireLight(i.positionWS, (half3)N) : half3(0, 0, 0);
                half metal = _Metallic * (1.0 - enamel * 0.75) * (1.0 - gem);
                rough = lerp(rough, 0.12, gem);

                half3 f0 = lerp(half3(0.05, 0.05, 0.05), alb, metal);
                half3 c = alb * (1.0 - 0.85 * metal) * (lit * lerp(0.55, 1.0, ao) + amb * ao + wand + fire);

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
                half3 env = SRVolColor(i.positionWS + R * 1.1 + Ng * 0.1) * _Diffuse * open;
                // how bright the place is decides how bright the reflection cube is
                half place = dot(irr + fire * 0.7 + wand * 0.35, half3(0.33, 0.34, 0.33)) + 0.03 * open;
                half3 tintL = (irr + fire * 0.7 + wand * 0.35 + 0.02) / (place + 0.02);
                half3 cube = SAMPLE_TEXTURECUBE_LOD(_EnvCube, sampler_EnvCube, R, rough * 5.0).rgb * lerp(half3(1, 1, 1), tintL, 0.6);
                env = env * 0.5 + cube * (place * _Env * 3.0) + _AmbCol.rgb * _Ambient * open * (R.y * 0.5 + 0.9);
                c += F * env * ((1.0 - rough * 0.6) * lerp(0.7, 1.3, metal) * ao);
                c += F * (wand + fire) * 0.7 * (1.0 - rough);
                // gemstone: light that seems to come from inside (a refracted look into the cube, stronger where the facet turns away)
                float3 RR = refract(-V, N, 0.62);
                half3 inside = SAMPLE_TEXTURECUBE_LOD(_EnvCube, sampler_EnvCube, RR * float3(1, -1, 1), 1.0).rgb;
                float3 gp = i.positionWS + RR * 0.035; half4 v1 = gem > 0.5 ? SAMPLE_TEXTURE2D_LOD(_NormalMap, sampler_BaseMap, gp.xy * 5.0 + gp.z * 3.0, 3.5) : half4(0.5, 0.5, 0.5, 1); half veil = smoothstep(0.35, 0.80, v1.b);
                half facet = saturate(dot(RR, normalize(float3(0.4, -0.7, 0.3))));
                half fa = saturate(dot(N, normalize(float3(0.55, 0.45, 0.70)))), fb = saturate(dot(N, normalize(float3(-0.75, 0.15, -0.35)))), fc = saturate(dot(N, V));
                half cut = 0.025 + 1.10 * fa * fa * fa * fa + 0.30 * fb * fb * fb + 0.75 * facet * facet * facet * facet;       // every facet its own depth
                half heart = fc * fc * fc * 0.45;                                                               // the glow in the middle of the stone
                half3 hot = lerp(gemAlb * (gemAlb + 0.10), saturate(gemAlb * 1.45 + 0.035), smoothstep(0.05, 0.9, cut + heart)); gemAlb = hot;      // dark at the edges, pale fire in the middle
                half3 gemC = gemAlb * (0.45 + 1.05 * veil) * ((cut + heart) * _GemGlow + inside * (0.35 + 0.8 * _GemGlow)) + SAMPLE_TEXTURECUBE_LOD(_EnvCube, sampler_EnvCube, R, 0.5).rgb * (0.05 + 0.9 * fres) * 0.55 + half3(1, 1, 1) * (pow(fa, 40.0) * 0.8 + pow(saturate(dot(normalize(float3(0.55, 0.45, 0.70) + V), N)), 90.0) * 1.2) * open;
                c = lerp(c, gemC * lerp(open, 1.0, 0.35), gem);
                half selfK = lerp(1.0, 0.04 + 1.3 * cut + 0.5 * heart * veil, gem);

                half pit = _Pit * saturate((-h - 0.2) / 3.1);
                c = lerp(c, half3(0.001, 0.007, 0.008), pit * 0.82);
                c = 1.0 - exp(-c * 1.35);          // soft shoulder: candle light never burns out to flat orange
                return half4(c + _Emit.rgb * _Emit.a + _SelfLight.rgb * lerp(alb, gemAlb, gem) * (0.5 * selfK), 1);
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
                half4 _EnamelColor, _SelfLight, _Color;
                float4 _FadeDistance;
                half _Engrave, _MapMode, _Env, _GemGlow, _Chamber, _FadeDuration;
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
