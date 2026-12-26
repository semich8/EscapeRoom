// V10: shared helpers of the two "PBR-lite" room shaders (SnakeRoom/FireLitPBR and SnakeRoom/BakedPBR).
// "PBR-lite" = what a Quest 2 can afford: ONE extra texture read (a small tiling detail normal map, alpha = cavity), a per-pixel bumped normal, a soft specular highlight from the fire
// lights (or from the fixed light of the baked shader) and a cheap made-up "environment" reflection (a two-colour gradient, no reflection probe and no baking needed).
// Before including this file the shader must declare:  TEXTURE2D(_DetailNormal); SAMPLER(sampler_DetailNormal);  and the per-material values
//   _DetailTiling (metres per tile, world mode), _DetailUVScale (tiles per mesh UV, mesh mode), _DetailMode (0 = world-space planar, 1 = mesh UV), _DetailStrength,
//   _Smoothness, _Metallic, _EnvStrength, _Cavity, and TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
#ifndef SNAKEROOM_PBR_INCLUDED
#define SNAKEROOM_PBR_INCLUDED

// Which side of the surface is facing us decides how the world-planar projection is laid on it: uv = world position on the other two axes. Same for every map of a surface, so colour,
// normal, roughness and occlusion of a scan always stay in step with each other.
void SRPlanar(float3 positionWS, float3 Ng, out float2 uv, out float3 U, out float3 W)
{
    float3 a = abs(Ng);
    if (a.y >= a.x && a.y >= a.z) { uv = positionWS.xz; U = float3(1, 0, 0); W = float3(0, 0, 1); }
    else if (a.x >= a.z)          { uv = positionWS.zy; U = float3(0, 0, 1); W = float3(0, 1, 0); }
    else                          { uv = positionWS.xy; U = float3(1, 0, 0); W = float3(0, 1, 0); }
    uv /= max(_DetailTiling, 0.05);
}

// The uv for the colour map. Normal materials: the mesh uv. Scan materials (_DetailMode >= 2): the same world-planar uv as the normal and mask maps.
float2 SRAlbedoUV(float3 positionWS, float3 Ng, float2 meshUV)
{
    if (_DetailMode > 1.5)
    {
        float2 uv; float3 U; float3 W;
        SRPlanar(positionWS, Ng, uv, U, W);
        return uv;
    }
    return meshUV;
}

// Bumped normal.
//  _DetailMode 0: small tiling detail normal (alpha = cavity), world planar.   1: the same, along the mesh uv (things that move).
//  _DetailMode 2: a matching scan set: _DetailNormal = full normal map, _MaskMap = (R occlusion, G roughness), all world planar with the colour map. Roughness comes from the scan.
// smoothOut is the smoothness to use for the highlights. It is lowered where the bump is strong (the usual cure for sparkling highlights on bumpy surfaces: rough surfaces have wide, soft highlights).
float3 SRDetailNormal(float3 positionWS, float3 Ng, float2 meshUV, out half cavity, out half smoothOut)
{
    float3 pert;
    float bump;
    if (_DetailMode > 1.5)
    {
        float2 uv; float3 U; float3 W;
        SRPlanar(positionWS, Ng, uv, U, W);
        float4 t = SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, uv);
        half4 mk = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv);
        half2 n = (half2)(t.xy * 2.0 - 1.0);
        pert = U * n.x + W * n.y;
        cavity = (half)lerp(1.0, mk.r, _Cavity);
        pert -= Ng * dot(Ng, pert);
        bump = length(pert) * _DetailStrength;
        smoothOut = (half)((1.0 - mk.g) * _Smoothness * 2.0 / (1.0 + 2.0 * bump * bump));
        return normalize(Ng + pert * _DetailStrength);
    }
    float4 t;
    if (_DetailMode > 0.5)
    {
        float2 uv = meshUV * _DetailUVScale;
        t = SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, uv);
        float3 dp1 = ddx(positionWS);
        float3 dp2 = ddy(positionWS);
        float2 du1 = ddx(uv);
        float2 du2 = ddy(uv);
        float3 dp2perp = cross(dp2, Ng);
        float3 dp1perp = cross(Ng, dp1);
        float3 T = dp2perp * du1.x + dp1perp * du2.x;
        float3 B = dp2perp * du1.y + dp1perp * du2.y;
        float invmax = rsqrt(max(max(dot(T, T), dot(B, B)), 1e-8));
        half2 n = (half2)(t.xy * 2.0 - 1.0);
        pert = (T * n.x + B * n.y) * invmax;
    }
    else
    {
        float2 uv; float3 U; float3 W;
        SRPlanar(positionWS, Ng, uv, U, W);
        t = SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, uv);
        half2 n = (half2)(t.xy * 2.0 - 1.0);
        pert = U * n.x + W * n.y;
    }
    pert -= Ng * dot(Ng, pert);                     // only the part that lies in the surface
    cavity = (half)lerp(1.0, t.a, _Cavity);         // small crevices are a little darker (depth without any real light)
    bump = length(pert) * _DetailStrength;
    smoothOut = (half)(_Smoothness / (1.0 + 2.0 * bump * bump));
    return normalize(Ng + pert * _DetailStrength);
}

// A little cold light from above, so the shadow side is not just "less yellow": warm fire against cool moonlit stone.
half3 SRCoolFill(half3 N)
{
    return half3(0.030, 0.050, 0.095) * (half)saturate(N.y * 0.5 + 0.5);
}

// A made-up surrounding: cold moonlit vault above, warm firelit stone below. Cheap, stable, no flicker.
half3 SREnvColor(float3 R)
{
    half up = (half)saturate(R.y * 0.5 + 0.5);
    return lerp(half3(0.30, 0.17, 0.09), half3(0.17, 0.22, 0.31), up);
}

// Only compiled when the shader has included SnakeRoomFire.hlsl (FireLitPBR does; BakedPBR has no fire lights and must not see this function).
#ifdef SNAKEROOM_FIRE_LIGHT_INCLUDED
// One loop for the fire lights: the wrapped diffuse (same as SRFireLight in SnakeRoomFire.hlsl) AND a soft highlight. Needs SnakeRoomFire.hlsl included first.
half3 SRFireLightPBR(float3 positionWS, half3 N, half3 V, half smoothness, half3 specTint, out half3 spec)
{
    half3 diff = 0;
    spec = 0;
    float expo = lerp(6.0, 64.0, smoothness * smoothness);        // V10.1: was up to 200 (tiny, sparkling highlights)
    float norm = (expo + 8.0) * 0.03;
    [unroll]
    for (int i = 0; i < SR_FIRE_MAX; i++)
    {
        float range = _SRFirePos[i].w;
        if (range > 0.0)
        {
            float3 toLight = _SRFirePos[i].xyz - positionWS;
            float d2 = dot(toLight, toLight);
            float r = d2 / (range * range);
            float window = saturate(1.0 - r * r);
            window *= window;
            float3 L = toLight * rsqrt(max(d2, 1e-4));
            float att = window / (1.0 + d2 * 0.16);
            half ndl = (half)saturate(dot(N, L) * 0.7 + 0.3);
            diff += _SRFireCol[i].rgb * (half)(att * ndl);
            float3 H = normalize(L + V);
            float nh = saturate(dot(N, H));
            float sp = min(pow(nh, expo) * norm, 1.5) * saturate(dot(N, L) * 4.0);
            spec += _SRFireCol[i].rgb * (half)(att * sp);
        }
    }
    spec *= specTint;
    return diff;
}
#endif // SNAKEROOM_FIRE_LIGHT_INCLUDED

#endif
