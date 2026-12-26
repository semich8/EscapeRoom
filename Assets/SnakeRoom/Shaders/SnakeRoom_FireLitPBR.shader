// SnakeRoom/FireLitPBR (V10): SnakeRoom/FireLit (same properties, same fire light, same wand light, same fade) plus "PBR-lite" surface detail:
// a bump from a small detail normal map, soft fire-light highlights, a cheap reflection and a little cavity darkening. A material switches between the two shaders without losing its settings.
// Not changed: SnakeRoom/FireLit itself and the team's shaders. Quest 2: one extra texture read, no extra pass, no real-time shadows.
Shader "SnakeRoom/FireLitPBR"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Lit ("Lit (1) / Unlit (0)", Range(0, 1)) = 1
        _SelfLight ("Self light (a little fill, e.g. so the player's hands still read at night)", Color) = (0, 0, 0, 0)
        _FadeDuration ("Spawn fade duration (s)", Float) = 2.5
        _FadeDistance ("Distance fade (x = fully visible within, y = hidden beyond)", Vector) = (1000, 1001, 0, 0)
        [Toggle(_DITHER_FADE)] _DitherFade ("Dithered fade (instead of fading into the fog colour)", Float) = 0
        [HideInInspector] _AlphaToMask ("Alpha to coverage (with the dithered fade)", Float) = 0
        [Header(V10 surface detail)]
        _DetailNormal ("Detail normal (RGB = normal, A = cavity)", 2D) = "bump" {}
        _DetailMode ("Detail mode (0 = world planar, 1 = mesh UV, 2 = matching scan set: colour + normal + mask, world planar)", Range(0, 2)) = 0
        _DetailTiling ("World mode: metres per tile", Float) = 1.6
        _DetailUVScale ("Mesh mode: tiles per UV", Float) = 4
        _DetailStrength ("Bump strength", Range(0, 2)) = 1
        _Smoothness ("Smoothness (soft highlights)", Range(0, 1)) = 0.3
        _Metallic ("Metallic (tints the highlights with the colour)", Range(0, 1)) = 0
        _EnvStrength ("Reflection strength", Range(0, 1)) = 0.15
        _MaskMap ("Scan mask (R occlusion, G roughness), mode 2 only", 2D) = "white" {}
        _Cavity ("Cavity darkening", Range(0, 1)) = 0.6
        [HideInInspector] _V10Applied ("V10 marker", Float) = 0
        [Header(V12 baked light volume)]
        [Toggle(_SRVOL)] _UseVol ("Use the light volume", Float) = 0
        _VolGain ("Volume strength (also follows the room's ambient light, so the dark start stays dark)", Range(0, 4)) = 1
        [NoScaleOffset] _VolCol ("Light volume", 3D) = "gray" {}
        [NoScaleOffset] _VolDir ("Light volume direction, occlusion", 3D) = "gray" {}
        _VolMin ("Volume min", Vector) = (0, 0, 0, 0)
        _VolInv ("Volume 1/size", Vector) = (1, 1, 1, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Lit;
            half4 _SelfLight;
            float _FadeDuration;
            float4 _FadeDistance;
            float _DetailMode;
            float _DetailTiling;
            float _DetailUVScale;
            float _DetailStrength;
            float _Smoothness;
            float _Metallic;
            float _EnvStrength;
            float _Cavity;
            float _V10Applied;
            float _UseVol;
            float _VolGain;
            float4 _VolMin;
            float4 _VolInv;
        CBUFFER_END

        #include "Assets/Shaders/WandLight.hlsl"
        #include "Assets/SnakeRoom/Shaders/SnakeRoomFire.hlsl"

        // 0 = hidden, 1 = fully visible.
        float ForestFade(float3 positionWS, float spawnTime)
        {
            float timeFade = smoothstep(0.0, max(_FadeDuration, 0.01), _Time.y - spawnTime);
            float dist = length(positionWS.xz - _WorldSpaceCameraPos.xz);
            float distanceFade = 1.0 - smoothstep(_FadeDistance.x, _FadeDistance.y, dist);
            return timeFade * distanceFade;
        }

        static const float kBayer4[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        float BayerThreshold(float2 pixel)
        {
            uint2 p = uint2(pixel) & 3u;
            return (kBayer4[p.y * 4 + p.x] + 0.5) / 16.0;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            AlphaToMask [_AlphaToMask]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma shader_feature_local _DITHER_FADE
            #pragma shader_feature_local_fragment _SRVOL
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DetailNormal);
            SAMPLER(sampler_DetailNormal);
            TEXTURE2D(_MaskMap);
            SAMPLER(sampler_MaskMap);

            #include "Assets/SnakeRoom/Shaders/SnakeRoomPBR.hlsl"
            #include "Assets/SnakeRoom/V12/Shaders/SRVolume.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 spawn : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 lighting : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                half fade : TEXCOORD3;
                float3 positionWS : TEXCOORD4;
                half3 normalWS : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = (half3)normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);

                Light mainLight = GetMainLight();
                half3 lit = mainLight.color * saturate(dot(normalWS, mainLight.direction)) + SampleSH(normalWS);
                output.lighting = lerp(half3(1, 1, 1), lit, _Lit);

                output.fogFactor = ComputeFogFactor(pos.positionCS.z);
                output.fade = (half)ForestFade(pos.positionWS, input.spawn.x);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half alpha = 1;
            #if defined(_DITHER_FADE)
                clip(input.fade - 0.001);
                alpha = saturate(input.fade * 1.25 - 0.125 + (BayerThreshold(input.positionCS.xy) - 0.5) * 0.25);
            #endif
                float3 Ng = normalize(input.normalWS);
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, SRAlbedoUV(input.positionWS, Ng, input.uv)) * _BaseColor;
                half cavity, smoothV;
                if (_DetailMode > 1.5)
                {   // V15: big blurred patches break the repeat; damp, darker stone near the floor and in streaks
                    float2 bu = SRAlbedoUV(input.positionWS, Ng, input.uv); half big = dot(SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, bu * 0.13 + 0.37, 3.0).rgb, half3(0.33, 0.34, 0.33)); half big2 = dot(SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, bu * float2(0.41, 0.07) + 0.11, 3.0).rgb, half3(0.33, 0.34, 0.33));
                    half rel = saturate(big / max(0.02, dot(SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, 0.5, 11).rgb, half3(0.33, 0.34, 0.33))) - 0.5); albedo.rgb *= lerp(0.62, 1.22, rel);
                    half wall = 1.0 - saturate(abs(Ng.y) * 1.4); half damp = wall * saturate(1.15 - (input.positionWS.y + 100.0) * 0.55 + (big2 * 3.0 - 0.6)); albedo.rgb *= lerp(half3(1, 1, 1), half3(0.46, 0.53, 0.47), saturate(damp) * 0.85);
                    albedo.rgb *= lerp(1.0, 0.55, wall * saturate((input.positionWS.y + 94.6) * 0.7));      // soot under the ceiling
                }
                float3 N = SRDetailNormal(input.positionWS, Ng, input.uv, cavity, smoothV);
                float3 V = normalize(_WorldSpaceCameraPos - input.positionWS);

                half3 specTint = lerp(half3(0.07, 0.07, 0.07), saturate(albedo.rgb * 1.3), (half)_Metallic);
                half3 diffuseAlbedo = albedo.rgb * (1.0 - 0.85 * (half)_Metallic);

                half falloff, beam;
                half3 wand = WandLight(input.positionWS, N, falloff, beam);
                half3 fireSpec;
                half3 fire = SRFireLightPBR(input.positionWS, (half3)N, (half3)V, smoothV, specTint, fireSpec) * _Lit;
                fireSpec *= _Lit;

                half3 R = (half3)reflect(-V, N);
                half fres = (half)pow(1.0 - saturate(dot(N, V)), 4.0);
                half3 env = SREnvColor(R) * lerp(specTint, half3(1, 1, 1), fres) * ((half)_EnvStrength * smoothV) * cavity;

                half3 volLit = 0;
            #if defined(_SRVOL)
                // the volume scales with the room's own ambient light: black before the first Lumos, as the game wants it
                half3 volIrr, volL; half volD, volAo;
                half volK = saturate(dot(input.lighting, half3(0.33, 0.34, 0.33)) * 190.0); volK *= volK * (half)_VolGain * _Lit * lerp(0.030, 1.0, saturate(max(_WandLightColor.r, max(_WandLightColor.g, _WandLightColor.b)) * 1.5));   // the room only opens up with Lumos
                volLit = SRVolLight(input.positionWS, Ng, N, volIrr, volL, volD, volAo) * volK;
                { half vl = dot(volLit, half3(0.3, 0.55, 0.15)); volLit = lerp(vl.xxx, volLit, 0.74) * lerp(0.42, 1.18, smoothstep(0.02, 0.55, vl)); }      // V14: pools of light, cooler and deeper shadow between them
                cavity *= lerp(0.45, 1.0, volAo);
                half volNh = saturate(dot(N, normalize(volL + V)));
                fireSpec += specTint * volIrr * (volK * volD * (half)pow(volNh, 4.0 + 60.0 * smoothV) * (0.3 + 2.0 * smoothV));
                env += SRVolColor(input.positionWS + R * 1.2) * specTint * (volK * (half)_EnvStrength * 2.0);
            #endif
                { half fl = dot(fire, half3(0.35, 0.5, 0.15)); half warm = saturate((fire.r - fire.g) * 4.0 / (fire.r + 0.02)); fire = lerp(fire, lerp(fl.xxx, fire, 0.62) * 0.78, warm); }      // V14: firelight without the orange paint
                half lightOn = 1.0 - 0.985 * (half)saturate(_SRDark); volLit *= lightOn; env *= lightOn;
                half3 color = diffuseAlbedo * (volLit + input.lighting * lightOn + wand * _Lit + fire + (SRCoolFill((half3)N) * _Lit * 0.55 + _SelfLight.rgb * 0.6) * lightOn) * cavity + fireSpec + env * _Lit;
                color = lerp(MixFog(color, input.fogFactor), color, saturate(beam * 2.0) * 0.6 * _Lit);
                color += _WandLightColor.rgb * (falloff * 0.12 * (1.0 - ComputeFogIntensity(input.fogFactor)));
            #if !defined(_DITHER_FADE)
                color = lerp(unity_FogColor.rgb, color, input.fade);
            #endif
                return half4(color, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _DITHER_FADE

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 spawn : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fade : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fade = (half)ForestFade(positionWS, input.spawn.x);
                return output;
            }

            half frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            #if defined(_DITHER_FADE)
                clip(input.fade - BayerThreshold(input.positionCS.xy));
            #endif
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
