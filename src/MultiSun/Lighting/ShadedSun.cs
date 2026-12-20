using UnityEngine;

namespace MultiSun.Lighting;

// One sun of the local system or of a planet: its direction and weight, the colours the edited atmosphere, water and cloud
// shaders read (Suns.cginc), and the star's simulator for its light.
internal readonly struct ShadedSun
{
    public readonly StarSimulator Simulator; // null for a sun built from values
    public readonly Vector3 Direction;  // toward the sun, world
    public readonly float Weight; // its flux at the planet relative to sun 0's
    public readonly Color Sunset0, Sunset1, Sunset2; // the game's _Global_SunsetColor0-2
    public readonly Color AtmosphereColor, SunriseColor;            // the atmosphere's _Color4 and _Sky4

    public ShadedSun(Vector3 direction, float weight, Color sunset0, Color sunset1, Color sunset2, Color atmosphereColor, Color sunriseColor, StarSimulator simulator = null)
    {
        Simulator = simulator;
        Direction = direction;
        Weight = weight;
        Sunset0 = sunset0;
        Sunset1 = sunset1;
        Sunset2 = sunset2;
        AtmosphereColor = atmosphereColor;
        SunriseColor = sunriseColor;
    }

    // The colours as StarSimulator.LateUpdate and PlanetSimulator.LateRefresh set them for the local star; White Mode's
    // sunset colours are white.
    public ShadedSun(StarSimulator star, Vector3 direction, float weight, bool whiteMode)
        : this(direction, weight, SunsetColor(whiteMode, star.sunsetColor0, star.useSunsetColor), SunsetColor(whiteMode, star.sunsetColor1, star.useSunsetColor),
            SunsetColor(whiteMode, star.sunsetColor2, star.useSunsetColor), star.sunAtmosColor, star.sunriseAtmosColor, star)
    {
    }

    private static Color SunsetColor(bool whiteMode, Color color, float amount) => whiteMode ? Color.white : Color.Lerp(Color.white, color, amount);
}
