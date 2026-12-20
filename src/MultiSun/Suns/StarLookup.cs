namespace MultiSun.Suns;

// Stars by index or by the planet id's star part; null when out of range or without a galaxy.
internal static class StarLookup
{
    internal static StarData StarAt(GalaxyData galaxy, int index) =>
        galaxy?.stars != null && (uint)index < (uint)galaxy.stars.Length ? galaxy.stars[index] : null;

    // A planet id is (star index + 1) * 100 + the planet's number.
    internal static StarData StarOfPlanet(GalaxyData galaxy, int planetId) => StarAt(galaxy, planetId / 100 - 1);
}
