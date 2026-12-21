using System.Collections.Generic;

namespace MultiSun.Suns;

// Where the suns come from: the galaxy generator that places and moves them (TitanWorlds today, maybe Galactic Scale
// later). Stars reads it once per galaxy and then every tick.
public interface ISunSource
{
    // The systems of these hosts (star ids) of a galaxy that TitanWorlds has just generated and checked, whose members
    // become suns, with the members as the source made them: StarData outside galaxy.stars, primary first.
    IReadOnlyList<SourceSystem> WideSystems(GalaxyData galaxy, IReadOnlyList<int> hostIds);

    // Each member's universe position at tick, in member order. A pure function of the tick, so every peer agrees.
    void Positions(StarData host, long tick, VectorLF3[] positions);
}

public readonly struct SourceSystem
{
    public SourceSystem(StarData host, IReadOnlyList<StarData> members)
    {
        Host = host;
        Members = members;
    }

    public StarData Host { get; }
    public IReadOnlyList<StarData> Members { get; }
}
