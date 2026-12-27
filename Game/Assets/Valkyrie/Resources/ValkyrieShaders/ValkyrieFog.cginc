// Дымка вдали. Своя, а не встроенная: сборка вырезает варианты встроенного тумана,
// если ни одна сцена его не включает, а у нас всё создаётся кодом.
#ifndef VALKYRIE_FOG_INCLUDED
#define VALKYRIE_FOG_INCLUDED

float4 _ValkFogColor;
float4 _ValkFogRange; // x — начало, y — конец
float4 _ValkGrade;    // x — насколько блёклые краски, y — насколько темнее, z — насколько холоднее; 0 — как есть

// Общие краски земли: приглушённые и холодноватые. Тёплым остаётся только огонь.
float3 ApplyValkGrade(float3 color)
{
    float light = dot(color, float3(0.30, 0.59, 0.11));
    color = lerp(color, light.xxx, _ValkGrade.x);
    color *= lerp(float3(1, 1, 1), float3(0.90, 0.97, 1.08), _ValkGrade.z);
    return color * (1.0 - _ValkGrade.y);
}

float3 ApplyValkFog(float3 color, float3 worldPos)
{
    float dist = distance(worldPos, _WorldSpaceCameraPos);
    float t = saturate((dist - _ValkFogRange.x) / max(1.0, _ValkFogRange.y - _ValkFogRange.x));
    t = t * (2.0 - t);
    return ApplyValkGrade(lerp(color, _ValkFogColor.rgb, t * _ValkFogColor.a));
}

#endif
