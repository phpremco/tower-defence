#ifndef GAME_SQUALL_FOG_INCLUDED
#define GAME_SQUALL_FOG_INCLUDED

// The sheets that stand outside the scene fog (the liquids, the boss marks: their vertex fog factor is meant for a
// perspective camera and comes to nothing under the game's orthographic one, and their looks were tuned so) still go
// under a squall with everything else. LevelWeatherView sets _SquallFogShare: 0 in clear air, 1 at the squall's
// height. The fog itself is worked out per pixel from the view depth, as the lit shaders do.
half _SquallFogShare;

half3 SquallFog(half3 colour, float3 positionWS)
{
    float viewZ = -TransformWorldToView(positionWS).z;
    half intensity = (half)ComputeFogIntensity(ComputeFogFactorZ0ToFar(max(viewZ - _ProjectionParams.y, 0.0)));
    return lerp(colour, lerp(unity_FogColor.rgb, colour, intensity), _SquallFogShare);
}

#endif
