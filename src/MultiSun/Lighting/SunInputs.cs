using System;
using System.Collections.Generic;
using MultiSun.Suns;
using UnityEngine;

namespace MultiSun.Lighting;

// The shader arrays of the suns, each SunRegistry.MaxSuns long; the entries past the suns weight 0.
internal sealed class SunArrays
{
    public readonly Vector4[] Directions = new Vector4[SunRegistry.MaxSuns];
    public readonly Vector4[] Sunset0 = new Vector4[SunRegistry.MaxSuns], Sunset1 = new Vector4[SunRegistry.MaxSuns], Sunset2 = new Vector4[SunRegistry.MaxSuns];
    public readonly Vector4[] AtmosphereColors = new Vector4[SunRegistry.MaxSuns], SunriseColors = new Vector4[SunRegistry.MaxSuns];
}

// Writes the suns' shader inputs (Suns.cginc), and sun 0 also into the game's single-sun inputs so that shaders that
// aren't edited see it. Each colour array reaches the GPU as its single input does: Unity makes a colour linear only
// for a Color in the shader's Properties (_Color4, _Sky4), not for a global (_Global_SunsetColor0-2).
internal static class SunInputs
{
    private static readonly SunArrays Shared = new();
    private static readonly Func<Color, Color> Linear = c => c.linear;

    // The water's directions (local planet) and every sun's sunset colours.
    public static void SetGlobals(IList<ShadedSun> suns)
    {
        Shader.SetGlobalInteger(SunShaderIds.SunCount, Pack(suns, Quaternion.identity, Shared, Linear));
        Shader.SetGlobalVectorArray(SunShaderIds.SunDirections, Shared.Directions);
        Shader.SetGlobalVectorArray(SunShaderIds.SunsetArrays[0], Shared.Sunset0);
        Shader.SetGlobalVectorArray(SunShaderIds.SunsetArrays[1], Shared.Sunset1);
        Shader.SetGlobalVectorArray(SunShaderIds.SunsetArrays[2], Shared.Sunset2);
        Shader.SetGlobalVector(SunShaderIds.SunDirection, suns[0].Direction);
        Shader.SetGlobalColor(SunShaderIds.SunsetColors[0], suns[0].Sunset0);
        Shader.SetGlobalColor(SunShaderIds.SunsetColors[1], suns[0].Sunset1);
        Shader.SetGlobalColor(SunShaderIds.SunsetColors[2], suns[0].Sunset2);
    }

    // A material that PlanetSimulator gives _SunDir: terrain, reform, atmosphere.
    public static void SetPlanet(Material material, IList<ShadedSun> suns)
    {
        Pack(suns, Quaternion.identity, Shared, Linear);
        material.SetVectorArray(SunShaderIds.PlanetDirections, Shared.Directions);
        material.SetVector(SunShaderIds.PlanetDirection, suns[0].Direction);
    }

    public static void SetAtmosphere(Material material, IList<ShadedSun> suns)
    {
        SetPlanet(material, suns);
        material.SetVectorArray(SunShaderIds.AtmosphereColors, Shared.AtmosphereColors);
        material.SetVectorArray(SunShaderIds.SunriseColors, Shared.SunriseColors);
        material.SetColor(SunShaderIds.AtmosphereColor, suns[0].AtmosphereColor);
        material.SetColor(SunShaderIds.SunriseColor, suns[0].SunriseColor);
    }

    // A cloud material (nephogram, particles): directions in the frame of the planet, which rotation turns.
    public static void SetClouds(Material material, Quaternion rotation, IList<ShadedSun> suns)
    {
        Pack(suns, Quaternion.Inverse(rotation), Shared, Linear);
        material.SetVectorArray(SunShaderIds.CloudDirections, Shared.Directions);
        material.SetVector(SunShaderIds.CloudDirection, (Vector3)Shared.Directions[0]);
    }

    // Fills the arrays from suns, directions turned by toFrame, the atmosphere's colours by linear; returns their count.
    internal static int Pack(IList<ShadedSun> suns, Quaternion toFrame, SunArrays arrays, Func<Color, Color> linear)
    {
        if (suns.Count is 0 || suns.Count > SunRegistry.MaxSuns)
            throw new ArgumentException($"{suns.Count} suns; 1 to {SunRegistry.MaxSuns} fit");
        for (var i = 0; i < SunRegistry.MaxSuns; i++)
        {
            if (i >= suns.Count)
            {
                arrays.Directions[i] = arrays.Sunset0[i] = arrays.Sunset1[i] = arrays.Sunset2[i] = arrays.AtmosphereColors[i] = arrays.SunriseColors[i] = Vector4.zero;
                continue;
            }
            var sun = suns[i];
            var direction = toFrame * sun.Direction;
            arrays.Directions[i] = new Vector4(direction.x, direction.y, direction.z, sun.Weight);
            arrays.Sunset0[i] = sun.Sunset0;
            arrays.Sunset1[i] = sun.Sunset1;
            arrays.Sunset2[i] = sun.Sunset2;
            arrays.AtmosphereColors[i] = linear(sun.AtmosphereColor);
            arrays.SunriseColors[i] = linear(sun.SunriseColor);
        }
        return suns.Count;
    }
}
