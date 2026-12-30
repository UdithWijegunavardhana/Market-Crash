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

// The color of the season: patches of a second color as wide as a tree, and snow on what faces the sky.
half3 InSeason(half3 albedo, float3 positionWS, half3 normalWS)
{
    float patches = sin(positionWS.x * 0.83 + 1.9 * sin(positionWS.z * 0.47)) * cos(positionWS.z * 0.71 + 1.3 * sin(positionWS.x * 0.39));
    albedo = lerp(albedo, _EmissionColor.rgb, _EmissionColor.a * smoothstep(-0.25, 0.35, patches));
    return lerp(albedo, half3(0.9, 0.94, 1.0), _Cutoff * smoothstep(0.05, 0.6, normalWS.y));
}

#ifdef UNIVERSAL_SIMPLE_LIT_PASS_INCLUDED
// The same steps as LitPassFragmentSimple, with the color of the season.
half4 LitInSeason(Varyings input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    SurfaceData surfaceData;
    InitializeSimpleLitSurfaceData(input.uv, surfaceData, false, false, false, false, false, false);
    surfaceData.albedo = InSeason(surfaceData.albedo, input.positionWS, normalize(input.normalWS));
    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    InitializeBakedGIData(input, inputData);
    half4 color = UniversalFragmentBlinnPhong(inputData, surfaceData, false, false, ReceiveShadows(), false);
    color.rgb = ClampExposed(inputData.preExposureMultiplier * BlendDistanceFog(color.rgb, input.positionCS));
    color.a = 1.0;
    return color;
}
#endif

#endif
