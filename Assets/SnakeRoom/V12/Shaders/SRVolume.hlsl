// V12: baked light volume. Two small 3D textures per room, made in the editor by SnakeRoomV12 (ray cast, with shadows, one soft bounce):
//   _VolCol.rgb = sqrt(light / 4),  _VolDir.rgb = main light direction * 0.5 + 0.5 (its length = how directional), a = ambient occlusion.
// The shader declares _VolMin.xyz (world) and _VolInv.xyz (1 / size) in its material block. Two texture reads replace every real-time light.
#ifndef SR_VOLUME_INCLUDED
#define SR_VOLUME_INCLUDED
TEXTURE3D(_VolCol); SAMPLER(sampler_VolCol);
TEXTURE3D(_VolDir);

half3 SRVolColor(float3 p)
{
    half3 c = SAMPLE_TEXTURE3D(_VolCol, sampler_VolCol, saturate((p - _VolMin.xyz) * _VolInv.xyz)).rgb;
    return c * c * 4.0;
}

// diffuse light on N; L / directional for highlights; ao
half3 SRVolLight(float3 p, float3 Ng, float3 N, out half3 irr, out half3 L, out half dirness, out half ao)
{
    float3 q = p + Ng * 0.16;
    irr = SRVolColor(q);
    half4 d = SAMPLE_TEXTURE3D(_VolDir, sampler_VolCol, saturate((q - _VolMin.xyz) * _VolInv.xyz));
    half3 v = d.xyz * 2.0 - 1.0;
    dirness = saturate(length(v));
    L = v / max(dirness, 1e-3);
    ao = d.a;
    half nl = saturate(dot((half3)N, L) * 0.85 + 0.15);
    return irr * lerp(0.45, nl, dirness);
}
#endif
