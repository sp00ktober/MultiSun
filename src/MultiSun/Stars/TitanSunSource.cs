using System.Collections.Generic;
using MultiSun.Suns;
using TitanWorlds.Api;

namespace MultiSun.Stars;

// ISunSource over TitanWorlds' central systems.
internal sealed class TitanSunSource : ISunSource
{
    // The one place that chooses which systems become suns: the wide ones; compact hosts stay TitanWorlds' own.
    public IReadOnlyList<SourceSystem> WideSystems(GalaxyData galaxy)
    {
        var systems = new List<SourceSystem>();
        foreach (var hostId in CentralSystems.HostStarIds(galaxy))
        {
            var host = galaxy.StarById(hostId);
            var members = CentralSystems.Members(galaxy, hostId);
            if (host != null && members.Count > 0 && TitanWorlds.Api.WideSystems.IsWide(galaxy, hostId))
                systems.Add(new SourceSystem(host, members));
        }
        return systems;
    }

    public void Positions(StarData host, long tick, VectorLF3[] positions) => CentralSystems.Positions(host.galaxy, host.id, tick, positions);

    // Stops TitanWorlds drawing the members and the centred sphere.
    public static void TakeOver(StarData host) => CentralSystems.TakeOver(host.galaxy, host.id);
}
