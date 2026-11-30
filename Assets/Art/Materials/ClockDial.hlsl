#ifndef CLOCK_DIAL_INCLUDED
#define CLOCK_DIAL_INCLUDED

// Units: 1 = clock radius, y points up. Turns go from 0 to 1, clockwise from the top.
// Shapes return the distance to their edge: negative inside, positive outside.

static const float CLOCK_TAU = 6.2831853;
static const float2 CLOCK_LIGHT = float2(-0.45, 0.89);

float2 ClockRotate(float2 p, float turn)
{
    float s, c;
    sincos(turn * CLOCK_TAU, s, c);
    return float2(p.x * c + p.y * s, p.y * c - p.x * s);
}

float2 PointOnCircle(float radius, float turn)
{
    return radius * float2(sin(turn * CLOCK_TAU), cos(turn * CLOCK_TAU));
}

float sdCircle(float2 p, float radius)
{
    return length(p) - radius;
}

float sdRing(float2 p, float radius, float thickness)
{
    return abs(length(p) - radius) - thickness * 0.5;
}

float sdBox(float2 p, float2 size)
{
    float2 d = abs(p) - size * 0.5;
    return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
}

float sdRhombus(float2 p, float2 size)
{
    float2 b = size * 0.5;
    p = abs(p);
    float h = clamp(((b.x - 2.0 * p.x) * b.x - (b.y - 2.0 * p.y) * b.y) / dot(b, b), -1.0, 1.0);
    return length(p - 0.5 * b * float2(1.0 - h, 1.0 + h)) * sign(p.x * b.y + p.y * b.x - b.x * b.y);
}

float opUnion(float a, float b)
{
    return min(a, b);
}

float opSubtract(float a, float b)
{
    return max(a, -b);
}

float opIntersect(float a, float b)
{
    return max(a, b);
}

float FillMask(float d, float aa)
{
    return saturate(0.5 - d / aa);
}

float OutlineMask(float d, float width, float aa)
{
    return saturate(0.5 + (width - d) / aa);
}

float4 ClockHash44(float4 p)
{
    p = frac(p * float4(0.1031, 0.1030, 0.0973, 0.1099));
    p += dot(p, p.wzxy + 33.33);
    return frac((p.xxyz + p.yzzw) * p.zywx);
}

void ClockCoords_float(float2 UV, float Progress, float Hours,
    out float2 P, out float R, out float AA, out float Turn, out float U, out float2 Dial, out float Edge)
{
    float progress = saturate(Progress);
    P = UV * 2.0 - 1.0;
    R = length(P);
    AA = max(fwidth(R), 1e-4);
    Turn = frac(atan2(P.x, P.y) / CLOCK_TAU + progress);
    U = Turn * max(Hours, 1.0);
    Dial = ClockRotate(P, progress);
    Edge = saturate((1.0 - R) / AA);
}

void HourSlices_float(float U, float Progress, float Hours, float4 Hour1, float4 Hour2, float4 Hour3, float4 Hour4, float4 Hour5,
    float Blend, float FutureFade, out float3 Out)
{
    float hours = max(Hours, 1.0);
    float hour = min(floor(U), hours - 1.0);
    float current = min(floor(saturate(Progress) * hours), hours - 1.0);
    float3 palette[5] = { Hour1.rgb, Hour2.rgb, Hour3.rgb, Hour4.rgb, Hour5.rgb };
    float v = U - 0.5;
    float3 sides[2];
    for (int n = 0; n < 2; n++)
    {
        float x = (hours > 1.0 ? saturate((floor(v) + n) / (hours - 1.0)) : 0.0) * 4.0;
        int k = min((int)x, 3);
        sides[n] = lerp(palette[k], palette[k + 1], x - k);
    }
    float blend = max(Blend, 1e-3);
    float3 color = lerp(sides[0], sides[1], smoothstep(0.5 - blend, 0.5 + blend, frac(v)));
    float gray = dot(color, float3(0.299, 0.587, 0.114));
    float3 future = lerp(color, gray.xxx, FutureFade) * (1.0 - 0.3 * FutureFade);
    Out = hour == current ? color : future;
}

void SpentArea_float(float Turn, float R, float AA, float Progress, out float Mask)
{
    float progress = saturate(Progress);
    float pixels = CLOCK_TAU * R / AA;
    float turn = Turn > (1.0 + progress) * 0.5 ? Turn - 1.0 : Turn;
    float start = turn * pixels + 1.0;
    float end = (progress - turn) * pixels + 0.5;
    Mask = progress > 0.0 ? saturate(min(start, end)) : 0.0;
}

void StarField_float(float2 Dial, float Progress, float Seconds, float StarsIn, float StarDensity, float StarAmount, float Seed,
    float IconSize, float TwinkleSpeed, out float Light)
{
    float progress = saturate(Progress);
    float cellSize = 2.0 / max(StarDensity, 1.0);
    float2 grid = floor(Dial / cellSize);
    Light = 0.0;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float2 cell = grid + float2(x, y);
            float4 h = ClockHash44(float4(cell, Seed, cell.x + cell.y));
            float alive = step(ClockHash44(float4(cell, Seed + 71.0, cell.x - cell.y)).x, StarAmount);
            float since = progress - lerp(StarsIn - 0.3, StarsIn, h.w);
            float2 q = abs(Dial - (cell + 0.25 + 0.5 * h.xy) * cellSize);
            float size = lerp(0.025, 0.075, h.z * h.z) * IconSize;
            float twinkle = 0.5 + 0.5 * sin(Seconds * TwinkleSpeed * (0.6 + h.z) + h.w * 40.0);
            float sparkle = saturate(1.0 - length(q) / (size * 0.45))
                + saturate(1.0 - q.x / (size * 0.18)) * saturate(1.0 - q.y / size)
                + saturate(1.0 - q.y / (size * 0.18)) * saturate(1.0 - q.x / size);
            float bright = 0.3 + 0.7 * twinkle + 1.5 * exp(-max(since, 0.0) * 50.0);
            Light = max(Light, sparkle * bright * smoothstep(0.0, 0.02, since) * alive);
        }
    }
    Light = saturate(Light);
}

void MoonShape_float(float2 P, float AA, float Progress, float Seconds, float MoonRise, float IconSize, float Orbit, float MoonSize,
    out float Glow, out float Mask)
{
    float progress = saturate(Progress);
    float show = smoothstep(MoonRise, MoonRise + 0.1, progress) * (1.0 - smoothstep(0.92, 1.0, progress));
    float2 moon = P - PointOnCircle(Orbit, lerp(0.3, -0.3, saturate((progress - MoonRise) / max(1.0 - MoonRise, 1e-3))));
    float radius = MoonSize * IconSize;
    float2 bite = PointOnCircle(0.6 * radius, progress * 0.5 + 0.04 * sin(Seconds * 0.7) + 0.143);
    float shape = opSubtract(sdCircle(moon, radius), sdCircle(moon - bite, radius * 0.85));
    Glow = exp(-max(sdCircle(moon, radius), 0.0) / (radius * 0.9)) * 0.35 * show;
    Mask = FillMask(shape, AA) * show;
}

void SunShape_float(float2 P, float AA, float Progress, float Seconds, float Sunset, float IconSize, float Orbit, float SunSize, float SunRays,
    out float Halo, out float Disc, out float3 Tint)
{
    float progress = saturate(Progress);
    float show = 1.0 - smoothstep(Sunset - 0.12, Sunset, progress);
    float2 sun = P - PointOnCircle(Orbit, lerp(0.15, -0.32, saturate(progress / max(Sunset, 1e-3))));
    float radius = SunSize * IconSize;
    float dist = sdCircle(sun, radius);
    float pulse = 0.85 + 0.15 * sin(Seconds * 2.5);
    float rays = smoothstep(0.3, 0.95, cos(atan2(sun.x, sun.y) * floor(SunRays) + Seconds * 0.8))
        * saturate(1.0 - dist / (radius * 0.9)) * step(0.0, dist);
    float glow = exp(-max(dist, 0.0) / (radius * 0.7)) * 0.55 * pulse;
    Halo = saturate(glow + rays * 0.8 * pulse) * show;
    Disc = FillMask(dist, AA) * show;
    Tint = lerp(float3(1.0, 1.0, 1.0), float3(1.0, 0.62, 0.42), smoothstep(0.0, Sunset, progress));
}

void CloudPuffs_float(float2 P, float AA, float Seconds, float CloudSize, float CloudSpeed, float4 CloudColor, float Night,
    out float3 Out, out float Mask)
{
    float3 tint = lerp(CloudColor.rgb, CloudColor.rgb * float3(0.45, 0.5, 0.65), Night);
    float size = max(CloudSize, 1e-3);
    float3 sum = float3(0.0, 0.0, 0.0);
    Mask = 0.0;
    for (int j = 0; j < 3; j++)
    {
        float drift = frac(Seconds * CloudSpeed * (0.8 + 0.2 * j) + j * 0.37);
        float2 c = (P - float2(lerp(-1.25, 1.25, drift), 0.42 - 0.4 * j)) / size;
        float puff = opUnion(opUnion(sdCircle(c, 0.1), sdCircle(c - float2(-0.1, -0.03), 0.07)), sdCircle(c - float2(0.1, -0.035), 0.065));
        puff = opIntersect(puff, -0.065 - c.y);
        for (int b = 0; b < 4; b++)
            puff = opUnion(puff, sdCircle(c - float2(-0.12 + 0.08 * b, -0.065), 0.04));
        puff *= size;
        float show = smoothstep(0.05, 0.25, drift) * (1.0 - smoothstep(0.75, 0.95, drift)) * saturate(0.5 + 0.8 * sin(Seconds * 0.21 + j * 2.3));
        float cover = FillMask(puff, AA) * show * CloudColor.a;
        sum = lerp(sum, tint * (0.85 + 0.15 * saturate(c.y / 0.1 + 0.5)), cover);
        Mask += cover * (1.0 - Mask);
    }
    Out = sum / max(Mask, 1e-4);
}

void HourMarks_float(float2 Dial, float U, float Hours, float AA, float RimWidth, float DividerWidth, float DividerLength, float HandOutline,
    out float Outline, out float Fill, out float Shade)
{
    float2 mark = ClockRotate(Dial, -round(U) / max(Hours, 1.0));
    float shape = sdRhombus(mark - float2(0.0, 1.0 - RimWidth - DividerLength * 0.5 + 0.01), float2(DividerWidth, DividerLength));
    Outline = OutlineMask(shape, HandOutline * 0.7, AA);
    Fill = FillMask(shape, AA);
    Shade = saturate(0.5 - mark.x / max(DividerWidth * 0.5, 1e-3) * 0.6);
}

void GoldRim_float(float2 P, float R, float AA, float U, float Hours, float Progress, float RimWidth, float4 GoldLight, float4 GoldDark,
    float4 OutlineColor, out float3 Out, out float Mask)
{
    float inner = 1.0 - RimWidth;
    float bevel = saturate((R - inner) / max(RimWidth, 1e-3)) * 2.0 - 1.0;
    float shine = dot(P / max(R, 1e-4), CLOCK_LIGHT) * bevel;
    float3 rim = lerp(GoldDark.rgb, GoldLight.rgb, saturate(0.5 + 0.6 * shine)) + pow(saturate(shine), 6.0) * 0.3;
    float2 rivet = P - PointOnCircle(inner + RimWidth * 0.5, round(U) / max(Hours, 1.0) - saturate(Progress));
    float radius = RimWidth * 0.26;
    rim = lerp(rim, OutlineColor.rgb, FillMask(sdCircle(rivet, radius), AA));
    rim = lerp(rim, lerp(GoldDark.rgb, GoldLight.rgb, saturate(0.5 + 0.9 * dot(rivet / radius, CLOCK_LIGHT))), FillMask(sdCircle(rivet, radius * 0.65), AA));
    rim = lerp(rim, OutlineColor.rgb, FillMask(0.975 - R, AA) * OutlineColor.a);
    float edge = OutlineMask(abs(R - inner), 0.015, AA) * OutlineColor.a;
    Out = lerp(rim, OutlineColor.rgb, edge);
    Mask = max(FillMask(inner - R, AA), edge);
}

void ClockHand_float(float2 P, float AA, float HandWidth, float HandOutline, float HandLength, float RingHeight, float RingSize,
    float TipWidth, float TipLength, float TailLength, float TailSize, float HubSize,
    out float Outline, out float Fill, out float Shade, out float Screw)
{
    float tipCenter = HandLength - TipLength * 0.4;
    float shaftTop = tipCenter - TipLength * 0.18;
    float2 ring = P - float2(0.0, RingHeight);

    float shaft = sdBox(P - float2(0.0, (shaftTop - TailLength) * 0.5), float2(HandWidth, shaftTop + TailLength));
    shaft = opSubtract(shaft, sdCircle(ring, RingSize - HandWidth * 0.45));

    float hand = shaft;
    hand = opUnion(hand, sdRing(ring, RingSize, HandWidth * 0.9));
    hand = opUnion(hand, sdRhombus(P - float2(0.0, tipCenter), float2(TipWidth, TipLength)));
    hand = opUnion(hand, sdCircle(P - float2(0.0, -TailLength), TailSize));
    hand = opUnion(hand, sdCircle(P, HubSize));

    Outline = OutlineMask(hand, HandOutline, AA);
    Fill = FillMask(hand, AA);
    Shade = saturate(0.55 - P.x * 9.0 + P.y * 0.2);
    Screw = FillMask(sdCircle(P, 0.03), AA);
}

#endif
