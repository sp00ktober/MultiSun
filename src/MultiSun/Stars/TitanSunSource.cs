using System;
using System.Collections.Generic;
using System.Linq;
using MultiSun.Suns;
using TitanWorlds.Api;

namespace MultiSun.Stars;

// ISunSource over TitanWorlds' central systems.
internal sealed class TitanSunSource : ISunSource
{
    // Titan Worlds names the wide hosts (it decides which are wide, and a wide design never falls back to compact).
    public IReadOnlyList<SourceSystem> WideSystems(GalaxyData galaxy, IReadOnlyList<int> hostIds) =>
        hostIds.Select(hostId => new SourceSystem(galaxy.StarById(hostId) ?? throw new InvalidOperationException($"no star {hostId}"),
            CentralSystems.Members(galaxy, hostId))).ToList();

    public void Positions(StarData host, long tick, VectorLF3[] positions) => CentralSystems.Positions(host.galaxy, host.id, tick, positions);

    // Stops TitanWorlds drawing the members and the centred sphere.
    public static void TakeOver(StarData host) => CentralSystems.TakeOver(host.galaxy, host.id);
}
