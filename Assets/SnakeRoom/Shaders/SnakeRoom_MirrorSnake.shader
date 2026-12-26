// The snake's mirror copy. It is drawn only where the stencil number matches (inside the puddle / on the shield).
// Simple on purpose (cheap on Quest 2): a flat dark colour, a soft edge shading, fading with the distance from the mirror.
// Parts of the copy whose real snake would be inside a wall (outside the room box) are cut away, so nothing "shines through".
Shader "SnakeRoom/MirrorSnake"
{
    Properties
    {
        [IntRange] _StencilRef ("Stencil number", Range(1, 255)) = 1
        _Color ("Colour", Color) = (0.2, 0.4, 0.2, 1)
        _Glow ("Glow in the wet floor: 1 eyes, 0.45 gaze, 0 skin", Float) = 0
        _Plane ("Mirror plane (normal.xyz, d)", Vector) = (0, 1, 0, 0)
        _ClipMin ("Room box min", Vector) = (-100, -100, -100, 0)
        _ClipMax ("Room box max", Vector) = (100, 100, 100, 0)
        _FadeDistance ("Fade distance", Float) = 6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+2" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Mirror"
            Tags { "LightMode"="UniversalForward" }
            Stencil
            {
                Ref [_StencilRef]
                Comp Equal
                Pass Keep
            }
            ZTest Always
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha      // V13: a see-through reflection (it used to be a solid black shape)
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color; float _Glow;
                float4 _Plane;
                float4 _ClipMin;
                float4 _ClipMax;
                float _FadeDistance;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 original : TEXCOORD0;     // where this point is on the real snake
                float3 normalWS : TEXCOORD1;
                float3 viewWS : TEXCOORD2;
                float dist : TEXCOORD3;          // how far the real point is in front of the mirror
                half fogFactor : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                float signedDistance = dot(_Plane.xyz, positionWS) + _Plane.w;     // negative: behind the mirror
                output.original = positionWS - 2.0 * signedDistance * _Plane.xyz;  // reflect it back
                output.dist = -signedDistance;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceViewDir(positionWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // The real point must be in front of the mirror, and inside the room (not in a wall or behind it).
                clip(input.dist);
                float3 above = _ClipMax.xyz - input.original;
                float3 below = input.original - _ClipMin.xyz;
                clip(min(min(above.x, min(above.y, above.z)), min(below.x, min(below.y, below.z))));

                float3 n = normalize(input.normalWS);
                float3 v = normalize(input.viewWS);
                float rim = 1.0 - abs(dot(n, v));
                float fade = saturate(1.0 - input.dist / max(0.01, _FadeDistance));
                if (abs(_Plane.y) > 0.5)
                {
                    // V14: the wet floor. The snake's own dark skin, lit along its edge, seen only where water stands between the stones, stretched and broken by ripples
                    float2 g = input.positionCS.xy * 0.0; float3 at = input.original - 2.0 * (dot(_Plane.xyz, input.original) + _Plane.w) * _Plane.xyz;
                    float3 vd = normalize(input.viewWS); float2 fl = at.xz + vd.xz * (input.dist / max(vd.y, 0.12));      // the point of the floor we look at
                    float wob = sin(fl.x * 7.0 + _Time.y * 1.1 + sin(fl.y * 4.0)) * sin(fl.y * 8.0 - _Time.y * 0.9);
                    float pool = sin(fl.x * 1.31 + 0.7) * sin(fl.y * 1.13 + 1.9) + 0.55 * sin(fl.x * 2.9 + fl.y * 1.7) + 0.35 * sin(fl.y * 5.3 - fl.x * 3.1);
                    float wet = smoothstep(-0.55, 0.65, pool + wob * 0.18); float fres = 0.30 + 0.70 * pow(1.0 - saturate(vd.y), 2.5);
                    float glowing = saturate(_Glow);
                    float3 skin = float3(0.010, 0.015, 0.008) + float3(0.150, 0.120, 0.065) * pow(rim, 2.2) + float3(0.030, 0.034, 0.018) * saturate(n.y * 0.5 + 0.5);
                    float3 c = lerp(skin, float3(1.0, 0.74, 0.16) * 0.55, glowing);
                    return half4(MixFog(c, input.fogFactor), wet * fres * lerp(0.85, 0.75, glowing) * (glowing > 0.2 && glowing < 0.9 ? 0.30 * pow(1.0 - rim, 3.0) : 1.0) * lerp(0.25, 1.0, fade));
                }
                // V13: water, not a hole in the floor: the copy is see-through, brighter where the snake turns away from us, and broken up by small ripples
                float2 q = input.original.xz;
                float ripple = sin(q.x * 9.0 + _Time.y * 1.7 + sin(q.y * 5.0 + _Time.y)) * sin(q.y * 11.0 - _Time.y * 1.3);
                float scales = 1.0;
                float3 colour = (_Color.rgb * (0.35 + 0.75 * rim) * scales + float3(0.008, 0.018, 0.014)) * lerp(0.45, 1.0, fade);
                colour = lerp(colour, dot(colour, float3(0.3, 0.6, 0.1)) * float3(0.62, 0.95, 0.70), 0.65);      // the colour of the wet stone, not of a blue ghost
                colour = MixFog(colour, input.fogFactor);
                float bright = saturate(max(_Color.r, _Color.g) * 1.6 - 0.35);                    // the gaze itself mirrors as a faint shimmer
                return half4(colour, lerp(1.0, 0.42, bright) * saturate((0.26 + 0.36 * rim) * lerp(0.35, 1.0, fade) * (0.88 + 0.22 * ripple)));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
