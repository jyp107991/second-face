#ifndef SF_SEE_THROUGH_INCLUDED
#define SF_SEE_THROUGH_INCLUDED

// The see-through (Game PlaceReveal): what is built between the camera (_SF_RevealFrom) and somebody who must be seen dissolves
// in a screen-space dither, shadows kept. One opening is the player's (_SF_RevealAt: their chest, w its radius, 0 for off); in a fight every
// other fighter has one of their own (_SF_RevealMore, _SF_RevealCount), and openings that touch are one. Its radius narrows towards the camera.
float4 _SF_RevealAt, _SF_RevealFrom;
float4 _SF_RevealMore[12];
float _SF_RevealCount;

// How far one opening has dissolved a point: 0 none, 1 whole.
// low: from how far over (or under) the chest it dissolves; gap: how much of the line before them is left (but for what stands close before them over their chest); wide: its radius' share.
float OneOpening(float4 at, float3 p, float low, float gap, float wide)
{
    if (at.w <= 0.0 || p.y < at.y + low) return 0.0;
    float3 to = at.xyz - _SF_RevealFrom.xyz;
    float span = length(to);
    if (span < 0.5) return 0.0;
    float3 dir = to / span, d = p - _SF_RevealFrom.xyz;
    float along = dot(d, dir);
    if (along <= 0.0) return 0.0;
    // (a sheet or a car's side a hand before them hides them as well as a wall a step off: from the chest up it goes too, where it stands
    // on the camera's side of them and clear of their own body; a counter or a crate stays, V166)
    if (along > span - gap && (p.y < at.y + max(low, 0.0) || dot(at.xz - p.xz, dir.xz) < 0.22 * length(dir.xz))) return 0.0;
    float radius = at.w * lerp(0.45, 1.0, saturate(along / span)) * wide;
    return 1.0 - smoothstep(radius * 0.65, radius, length(d - dir * along));
}

void SeeThrough(float3 p, float4 positionCS, float low, float gap, float wide)
{
    if (_SF_RevealAt.w <= 0.0) return;
    float open = OneOpening(_SF_RevealAt, p, low, gap, wide);
    int n = min((int)_SF_RevealCount, 12);
    [loop] for (int i = 0; i < n; i++) open = max(open, OneOpening(_SF_RevealMore[i], p, low, gap, wide));
    if (open > frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715))))) clip(-1);
}
#endif
