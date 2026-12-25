// Дымка вдали. Своя, а не встроенная: сборка вырезает варианты встроенного тумана,
// если ни одна сцена его не включает, а у нас всё создаётся кодом.
#ifndef VALKYRIE_FOG_INCLUDED
#define VALKYRIE_FOG_INCLUDED

float4 _ValkFogColor;
float4 _ValkFogRange; // x — начало, y — конец

float3 ApplyValkFog(float3 color, float3 worldPos)
{
    float dist = distance(worldPos, _WorldSpaceCameraPos);
    float t = saturate((dist - _ValkFogRange.x) / max(1.0, _ValkFogRange.y - _ValkFogRange.x));
    t = t * (2.0 - t);
    return lerp(color, _ValkFogColor.rgb, t * _ValkFogColor.a);
}

#endif
