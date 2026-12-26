// SnakeRoom/V13Water: the water channel of the library. Looks down through moving water to a stone bed (parallax, no second mesh), darker with depth, small waves
// that mirror the candles and the moonlit windows (light volume), pale foam along the banks. _BaseMap = noise; the freezing script moves its offset (the current).
Shader "SnakeRoom/V13Water"
{
    Properties
    {
        _BaseMap ("Waves (noise)", 2D) = "gray" {}
        _BaseColor ("Water colour", Color) = (0.010, 0.050, 0.062, 1)
        [NoScaleOffset] _BedMap ("Stone bed", 2D) = "gray" {}
        [NoScaleOffset] _EnvCube ("Reflection", Cube) = "black" {}
        _Depth ("Depth (m)", Float) = 0.55
        _BoxMin ("Channel min (world xz)", Vector) = (0, 0, 0, 0)
        _BoxMax ("Channel max (world xz)", Vector) = (1, 1, 0, 0)
        [NoScaleOffset] _VolCol ("Light volume", 3D) = "gray" {}
        [NoScaleOffset] _VolDir ("Light volume direction", 3D) = "gray" {}
        _VolMin ("Volume min", Vector) = (0, 0, 0, 0)
        _VolInv ("Volume 1/size", Vector) = (1, 1, 1, 0)
    }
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
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BedMap); SAMPLER(sampler_BedMap); TEXTURECUBE(_EnvCube); SAMPLER(sampler_EnvCube);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BoxMin, _BoxMax, _VolMin, _VolInv;
                half4 _BaseColor;
                float _Depth;
            CBUFFER_END
            #include "Assets/SnakeRoom/V12/Shaders/SRVolume.hlsl"
            #include "Assets/Shaders/WandLight.hlsl"
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V2 { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V2 vert(A i) { V2 o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(V2 i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.ws.xz; float t = _Time.y;
                // the current runs along the channel (z)
                float2 a1 = p * 0.55 + float2(0.02, -0.16) * t + _BaseMap_ST.zw, a2 = p * 1.3 + float2(-0.05, -0.27) * t;
                const float e = 0.012;
                half h0 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, a1).r + 0.5 * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, a2).g;
                half hx = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, a1 + float2(e, 0)).r + 0.5 * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, a2 + float2(e, 0)).g;
                half hz = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, a1 + float2(0, e)).r + 0.5 * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, a2 + float2(0, e)).g;
                float3 N = normalize(float3((h0 - hx) * 1.9, 1, (h0 - hz) * 1.9));
                float3 V = normalize(GetCameraPositionWS() - i.ws);
                // look down to the bed; where the view meets the bank first, we see the bank's wall
                float3 R = refract(-V, N, 0.75);
                float2 slope = R.xz / max(-R.y, 0.25);
                float reach = _Depth;
                float2 lim = (slope > 0 ? (_BoxMax.xy - p) : (_BoxMin.xy - p)) / (abs(slope) < 1e-3 ? 1e-3 * (slope >= 0 ? 1 : -1) : slope);
                float dep = min(reach, max(min(lim.x, lim.y), 0.0));
                float2 bed = p + slope * dep;
                half3 stone = SAMPLE_TEXTURE2D(_BedMap, sampler_BedMap, (dep < reach - 0.001 ? float2(bed.x + bed.y, dep) : bed) / 1.6).rgb;
                half3 irr = SRVolColor(i.ws + float3(0, 0.25, 0));
                float path = dep * length(float3(slope.x, 1, slope.y));
                half3 absorb = exp(-path * float3(3.4, 1.35, 1.05));
                half caust = pow(saturate(h0 * 0.95), 5.0) * 2.0;
                half3 c = stone * irr * absorb * (0.8 + caust * absorb.g) + _BaseColor.rgb * (irr * 2.2 + 0.25) * (1.0 - absorb.g);
                // reflections
                half fres = 0.03 + 0.97 * pow(1.0 - saturate(dot(N, V)), 5.0);
                float3 rv = reflect(-V, N);
                half3 env = SRVolColor(i.ws + rv * 1.6) * 0.42 + SAMPLE_TEXTURECUBE_LOD(_EnvCube, sampler_EnvCube, rv, 1.0).rgb * (irr * 1.0 + 0.01);
                c = lerp(c, env, fres * 0.8);
                half fall, beam; half3 wand = WandLight(i.ws, (half3)N, fall, beam);
                c += wand * 0.05 + _WandLightColor.rgb * pow(saturate(dot(N, normalize(normalize(_WandLight.xyz - i.ws) + V))), 200.0) * fall * 1.2;
                // foam and wet edge along the two banks
                float bank = min(p.x - _BoxMin.x, _BoxMax.x - p.x);
                half foam = smoothstep(0.10, 0.0, bank + (h0 - 0.75) * 0.16) * (0.55 + 0.45 * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, a2 * 3.0).b);
                c = lerp(c, half3(0.55, 0.66, 0.68) * (irr * 1.4 + 0.02), foam * 0.45);
                c = 1.0 - exp(-c * 1.05);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
