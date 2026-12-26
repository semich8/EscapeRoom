// SnakeRoom/V13Basilisk: the Basilisk's skin (body, tail, skull, jaw). Same inputs and same petrify properties as SnakeRoom/SnakeSkin (the snake script and the
// reflections read _BaseColor, _SelfLight, _Stone*), new surface: overlapping keeled scales, dark back with blotches, pale belly plates, wet light, stone with cracks.
Shader "SnakeRoom/V13Basilisk"
{
    Properties
    {
        _BaseMap ("Scales (albedo, alpha = shine)", 2D) = "white" {}
        [Normal] _BumpMap ("Scales (normal map)", 2D) = "bump" {}
        [NoScaleOffset] _NoiseMap ("Noise", 2D) = "gray" {}
        [NoScaleOffset] _StoneMap ("Stone scan", 2D) = "gray" {}
        [NoScaleOffset] _EnvCube ("Reflection", Cube) = "black" {}
        _Rep ("Pictures round the body (whole number)", Float) = 2
        _BackColor ("Back", Color) = (0.030, 0.045, 0.022, 1)
        _SideColor ("Flanks", Color) = (0.115, 0.135, 0.050, 1)
        _BellyColor ("Belly plates", Color) = (0.36, 0.31, 0.17, 1)
        _BumpScale ("Relief strength", Range(0, 2)) = 1
        [Toggle] _ShedMode ("Use the shed skin layout (stage 5b)", Float) = 0
        _Shed ("Shed layout: window start, window width, copies, picture width (pixels)", Vector) = (128, 85, 4, 512)
        _VRepeat ("Shed layout: pictures per texture length of snake", Float) = 4.3
        _ShedBump ("Shed layout: relief strength", Range(0, 3)) = 1
        _DetailNorm ("Brightness of the picture for the mouth and teeth", Float) = 1
        _Tint ("Scales tint", Color) = (1, 1, 1, 1)
        _BaseColor ("Reflection colour (puddle / shield)", Color) = (0.12, 0.28, 0.12, 1)
        _SelfLight ("Self light (a little fill)", Color) = (0.05, 0.09, 0.05, 1)
        _BoneColor ("Teeth colour", Color) = (0.62, 0.57, 0.42, 1)
        _FleshColor ("Mouth and tongue colour", Color) = (0.2, 0.035, 0.05, 1)
        _Gloss ("Shine of the wand's light", Range(0, 2)) = 0.5
        _GlossPower ("Shine sharpness", Range(2, 128)) = 28
        _StoneColor ("Stone colour", Color) = (0.5, 0.5, 0.52, 1)
        _StoneAmount ("Turn to stone (0..1)", Range(0, 1)) = 0
        _StoneSpread ("Stone spreads from the head (0 = all at once)", Range(0, 1.5)) = 0
        _StoneFloor ("Stone minimum", Range(0, 1)) = 0
        [Toggle(_SRVOL)] _UseVol ("Use the light volume (V12)", Float) = 0
        _VolGain ("Volume strength", Range(0, 4)) = 1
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
            half _BumpScale;
            float _Rep;
            half4 _BackColor, _SideColor, _BellyColor;
            half _ShedMode;
            float4 _Shed;
            float _VRepeat;
            half _ShedBump;
            half _DetailNorm;
            half4 _Tint;
            half4 _BaseColor;
            half4 _SelfLight;
            half4 _BoneColor;
            half4 _FleshColor;
            half _Gloss;
            half _GlossPower;
            half4 _StoneColor;
            half _StoneAmount;
            half _StoneSpread;
            half _StoneFloor;
            float _VolGain;
            float4 _VolMin;
            float4 _VolInv;
        CBUFFER_END

        // The wand's light and the room's candles (a shared file of the team; it only declares globals, it changes nothing).
        #include "Assets/Shaders/WandLight.hlsl"
        // stage 6c: the room's own fire light (bowl, torches, green flames), see SnakeRoomFire.hlsl
        #include "Assets/SnakeRoom/Shaders/SnakeRoomFire.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _SRVOL
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #include "Assets/SnakeRoom/V12/Shaders/SRVolume.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap); TEXTURE2D(_StoneMap);
            TEXTURECUBE(_EnvCube); SAMPLER(sampler_EnvCube);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 lighting : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                half3 normalWS : TEXCOORD4;
                half4 tangentWS : TEXCOORD5;
                half2 info : TEXCOORD6;       // x = distance along the snake, y = surface kind
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 tangentWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = (half3)normalWS;
                output.tangentWS = half4((half3)tangentWS, (half)(input.tangentOS.w * unity_WorldTransformParams.w));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.info = (half2)input.uv2;

                Light mainLight = GetMainLight();
                output.lighting = mainLight.color * saturate(dot(normalWS, mainLight.direction)) + SampleSH(normalWS);
                output.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.uv;
                float around = frac(uv.x); around = min(around, 1.0 - around) * 2.0;                 // 0 = the back, 1 = the belly
                half4 t = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv * _Rep);
                half4 big = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uv * float2(1.0, 1.0) + 0.13);
                half4 mid = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uv * float2(4.0, 4.0));
                half flesh = smoothstep(0.35, 0.65, min(input.info.y, 1.0));
                half bone = smoothstep(1.4, 1.8, input.info.y);
                flesh *= 1.0 - bone;
                half skin = 1.0 - saturate(flesh + bone);

                // colour of the scales: dark saddle blotches on the back, olive flanks, old-ivory belly plates
                half blotch = smoothstep(0.44, 0.58, big.r + 0.25 * mid.g - 0.10 - around * 0.35);
                half3 scales = lerp(_SideColor.rgb, _BackColor.rgb, saturate(blotch + 0.55 * smoothstep(0.45, 0.0, around)));
                scales *= 0.32 + 1.35 * t.b * (0.6 + 0.8 * mid.r);
                half old = smoothstep(0.62, 0.86, mid.g * 0.55 + t.b * 0.5); scales = lerp(scales, half3(0.155, 0.150, 0.105), old * 0.55);      // dry, worn scales
                scales *= lerp(0.05, 1.25, t.a * t.a);
                half belly = smoothstep(0.70, 0.77, around);
                float plate = frac(uv.y * _Rep * 9.0);
                half seam = smoothstep(0.0, 0.10, plate) * smoothstep(1.0, 0.93, plate);
                scales = lerp(scales, _BellyColor.rgb * (0.55 + 0.6 * mid.r) * lerp(0.18, 1.0, seam), belly);
                half3 albedo = lerp(scales * _Tint.rgb, _FleshColor.rgb * (0.55 + 0.9 * mid.g), flesh);
                albedo = lerp(albedo, _BoneColor.rgb * (0.65 + 0.5 * mid.r) , bone);
                half gloss = lerp((0.12 + 0.75 * t.a * t.a) * (0.35 + 1.0 * mid.b), 0.9, saturate(flesh + bone * 0.6));

                half3 Ng = normalize(input.normalWS);
                half3 tangentWS = normalize(input.tangentWS.xyz + 1e-4);
                half3 bitangentWS = cross(Ng, tangentWS) * input.tangentWS.w;
                half2 nm = (t.rg * 2.0 - 1.0) * _BumpScale;
                nm = lerp(nm, half2(0, (plate - 0.45) * 0.55), belly) * skin;
                half3 normalWS = normalize(Ng + tangentWS * nm.x + bitangentWS * nm.y);
                half3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                // the turn to stone spreads from the head (second UV x) to the tail: grey, dry, cracked
                half stone = saturate(max(_StoneFloor, _StoneAmount * (1.0 + _StoneSpread) - _StoneSpread * input.info.x));
                half luma = dot(albedo, half3(0.3, 0.59, 0.11));
                half4 fine = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uv * float2(11.0, 11.0));
                half crack = smoothstep(0.10, 0.02, SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uv * float2(1.6, 1.6) + (mid.rg - 0.5) * 0.09).a);
                // V15: real dressed stone (a scan) carries the colour; the scales stay as worn relief, veins and lichen break the grey
                half3 rock = SAMPLE_TEXTURE2D(_StoneMap, sampler_BumpMap, uv * float2(2.1, 2.1) * 0.55 + 0.21).rgb, rock2 = SAMPLE_TEXTURE2D(_StoneMap, sampler_BumpMap, uv.yx * float2(0.31, 0.37)).rgb;
                half rl = dot(rock, half3(0.33, 0.34, 0.33)), rl2 = dot(rock2, half3(0.33, 0.34, 0.33)); half worn = smoothstep(0.35, 0.75, big.g * 0.6 + mid.b * 0.4);
                half relief = lerp(lerp(0.16, 1.0, saturate(t.a * t.a * 1.15)), 0.80, worn * 0.20); relief = lerp(0.75, relief, skin);
                half3 stoneAlbedo = lerp(half3(0.120, 0.124, 0.126), half3(0.178, 0.174, 0.162), smoothstep(0.25, 0.80, big.b * 0.55 + mid.r * 0.45)) * lerp(0.75, 1.30, saturate(rl * 2.0)) * lerp(0.80, 1.20, saturate(rl2 * 2.0)) * relief;
                half vein = smoothstep(0.030, 0.0, abs(big.r - 0.5 + (fine.g - 0.5) * 0.05)); stoneAlbedo = lerp(stoneAlbedo, half3(0.27, 0.26, 0.235), vein * 0.22);                 // pale mineral veins
                stoneAlbedo = lerp(stoneAlbedo, half3(0.038, 0.056, 0.030), smoothstep(0.56, 0.78, mid.r * 0.5 + big.r * 0.5) * 0.35 * (1.0 - 0.5 * t.a));      // moss in the hollows
                half lichen = smoothstep(0.56, 0.68, fine.r * 0.45 + mid.g * 0.55) * saturate(input.normalWS.y + 0.45); stoneAlbedo = lerp(stoneAlbedo, half3(0.24, 0.24, 0.19) * (0.6 + 0.8 * fine.g), lichen * 0.14);
                stoneAlbedo *= lerp(0.42, 1.0, saturate(input.normalWS.y * 0.75 + 0.75));      // the underside lies in its own shadow
                stoneAlbedo *= (1.0 - 0.75 * crack * skin) * (1.0 - 0.72 * flesh);
                albedo = lerp(albedo, stoneAlbedo, stone);
                gloss *= 1.0 - 0.92 * stone;

                half falloff, beam;
                half3 wand = WandLight(input.positionWS, normalWS, falloff, beam);
                half3 fire = SRFireLight(input.positionWS, normalWS);
                { half fl = dot(fire, half3(0.35, 0.5, 0.15)); half warm = saturate((fire.r - fire.g) * 4.0 / (fire.r + 0.02)); fire = lerp(fire, fl.xxx * half3(1.06, 1.0, 0.90) + (fire - fl.xxx) * lerp(0.55, 0.15, stone), warm); }
                half open = lerp(0.10, 1.0, saturate(max(_WandLightColor.r, max(_WandLightColor.g, _WandLightColor.b)) * 1.5));
                half3 volLit = 0, volIrr = 0;
            #if defined(_SRVOL)
                {
                    half3 volL; half volD, volAo;
                    half3 vol = SRVolLight(input.positionWS, Ng, normalWS, volIrr, volL, volD, volAo);
                    half volK = saturate(dot(input.lighting, half3(0.33, 0.34, 0.33)) * 190.0);
                    volK *= volK * (half)_VolGain * open;
                    volIrr *= volK;
                    volLit = vol * volK; volLit = lerp(volLit, dot(volLit, half3(0.35, 0.5, 0.15)).xxx, 0.65 * stone);
                    half volNh = saturate(dot(normalWS, normalize(volL + V)));
                    volLit += volIrr * (gloss * 1.6 * pow(volNh, 34.0));
                }
            #endif
                half3 color = albedo * (input.lighting + wand + fire + volLit + _SelfLight.rgb * (1.0 - stone) * open);
                // wet skin: highlights of the wand and the fires, and a faint reflection of the room on the scales that turn away
                float3 toLight = _WandLight.xyz - input.positionWS; float d2 = max(dot(toLight, toLight), 1e-4);
                half nh = saturate(dot(normalWS, normalize(toLight * rsqrt(d2) + V)));
                color += _WandLightColor.rgb * (_Gloss * gloss * pow(nh, _GlossPower) * (falloff / (1.0 + d2 * 0.3) + beam * 0.7));
                half fres = pow(1.0 - saturate(dot(normalWS, V)), 4.0);
                half3 cube = SAMPLE_TEXTURECUBE_LOD(_EnvCube, sampler_EnvCube, reflect(-V, normalWS), 2.5).rgb;
                color += cube * (gloss * (0.05 + 0.65 * fres)) * (volIrr * 1.6 + fire * 0.8 + wand * 0.25 + 0.012 * open);

                color = lerp(MixFog(color, input.fogFactor), color, saturate(beam * 2.0) * 0.6);
                color += _WandLightColor.rgb * (falloff * 0.05 * (1.0 - ComputeFogIntensity(input.fogFactor)));
                return half4(color, 1.0);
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
