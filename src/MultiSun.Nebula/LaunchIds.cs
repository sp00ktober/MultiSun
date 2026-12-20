using MultiSun.Suns;

namespace MultiSun.Nebula;

// Nebula keys a launched projectile by its planet id: the star index of its sphere is planetId / 100 - 1, the planet is
// planetId % 100. A sun's sphere is not the star of the launching planet, so the packet carries the sun's id with the
// host planet's number ("virtual"), and the receiving peer maps it back to the host planet.
internal static class LaunchIds
{
    public static int ForSun(StarData sun, int planetId) => (sun.index + 1) * 100 + planetId % 100;

    // The planet a projectile of this id was launched from; ids of ordinary stars stay as they are.
    public static int ToHostPlanet(int planetId)
    {
        var star = StarLookup.StarOfPlanet(SunRegistry.Galaxy, planetId);
        return SunRegistry.IsSun(star) ? (SunRegistry.HostOf(star).index + 1) * 100 + planetId % 100 : planetId;
    }
}
