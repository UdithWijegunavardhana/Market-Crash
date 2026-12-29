#ifndef MARKETCRASH_FOLIAGE_INCLUDED
#define MARKETCRASH_FOLIAGE_INCLUDED

// Set by Weather.cs. x: strength, y: time that runs faster in strong wind.
float4 _Wind;

// Bends a point with the wind: not at all on the ground, more the higher it is.
float3 Sway(float3 positionOS)
{
    float3 world = TransformObjectToWorld(positionOS);
    float reach = saturate(world.y / 2.5);
    float gust = sin(dot(world.xz, float2(0.35, 0.22)) - _Wind.y);
    float flutter = sin(dot(world.xz, float2(2.1, 1.7)) - _Wind.y * 3.1);
    world.xz += float2(0.85, 0.5) * (gust * 0.7 + flutter * 0.3 + 0.25) * sqrt(reach) * 0.12 * _Wind.x;
    return TransformWorldToObject(world);
}

// The normal of the side that is seen, as leaves are single sheets.
half3 Facing(half3 normalWS, bool isFront)
{
    return isFront ? normalWS : -normalWS;
}

#endif
