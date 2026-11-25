#ifndef POSEFIGHT_ARENAFX_NOISE_INCLUDED
#define POSEFIGHT_ARENAFX_NOISE_INCLUDED

float ArenaHash13(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

float ArenaHash12(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float ArenaValueNoise3D(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);

    float a = ArenaHash13(i);
    float b = ArenaHash13(i + float3(1, 0, 0));
    float c = ArenaHash13(i + float3(0, 1, 0));
    float d = ArenaHash13(i + float3(1, 1, 0));
    float e = ArenaHash13(i + float3(0, 0, 1));
    float g = ArenaHash13(i + float3(1, 0, 1));
    float h = ArenaHash13(i + float3(0, 1, 1));
    float k = ArenaHash13(i + float3(1, 1, 1));

    return lerp(lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y),
                lerp(lerp(e, g, f.x), lerp(h, k, f.x), f.y), f.z);
}

float ArenaValueNoise2D(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = ArenaHash12(i);
    float b = ArenaHash12(i + float2(1, 0));
    float c = ArenaHash12(i + float2(0, 1));
    float d = ArenaHash12(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float ArenaFbm2D(float2 p)
{
    float v = 0.0;
    float amp = 0.5;
    for (int o = 0; o < 3; o++)
    {
        v += ArenaValueNoise2D(p) * amp;
        p = p * 2.03 + 17.17;
        amp *= 0.5;
    }
    return v / 0.875;
}

#endif
