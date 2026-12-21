using System.Collections.Generic;
using System.Linq;
using MultiSun.Suns;

namespace MultiSun.Tests.Support;

// Sun k of a system sits (k + 1) * spacing from its host plus the tick in x, and climbPerTick * tick in y.
internal sealed class FakeSunSource : ISunSource
{
    private readonly double _spacing;
    private readonly double _climbPerTick;

    public FakeSunSource(double spacing = GalaxyData.AU, double climbPerTick = 0)
    {
        _spacing = spacing;
        _climbPerTick = climbPerTick;
    }

    public List<SourceSystem> Systems { get; } = new();

    // The host ids Titan Worlds would pass: ascending.
    public IReadOnlyList<int> HostIds => Systems.Select(system => system.Host.id).OrderBy(id => id).ToList();

    public IReadOnlyList<SourceSystem> WideSystems(GalaxyData galaxy, IReadOnlyList<int> hostIds) =>
        Systems.Where(system => hostIds.Contains(system.Host.id)).ToList();

    public void Positions(StarData host, long tick, VectorLF3[] positions)
    {
        for (var index = 0; index < positions.Length; index++)
            positions[index] = host.uPosition + new VectorLF3((index + 1) * _spacing + tick, _climbPerTick * tick, 0);
    }
}
