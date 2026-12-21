using System;
using System.Collections.Generic;
using System.Linq;
using MultiSun.DarkFog;
using MultiSun.Suns;
using TitanWorlds.Api;

namespace MultiSun.Stars;

// Titan Worlds' hook for the suns: it calls this at the end of its generation, validates the spans and calls Discard on failure.
internal sealed class TitanSunProvider : ISunProvider
{
    private readonly ISunSource _source;
    private readonly Action<StarData> _takeOver;
    private readonly Func<long> _tick;

    internal TitanSunProvider(ISunSource source, Action<StarData> takeOver, Func<long> tick)
    {
        _source = source;
        _takeOver = takeOver;
        _tick = tick;
    }

    public IReadOnlyList<SunSpan> CreateSuns(GalaxyData galaxy, IReadOnlyList<int> wideHostIds)
    {
        var systems = StarAppender.Append(galaxy, _source, wideHostIds, _tick());
        foreach (var system in systems)
            _takeOver(system.Host); // after Filled, as the last step: Titan Worlds' failure path unregisters the systems
        Plugin.Log?.LogInfo($"MultiSun: {systems.Count} systems with suns, {galaxy.starCount} stars");
        return systems.OrderBy(system => system.Host.id).Select(system => new SunSpan(system.Host.id, system.Suns[0].id, system.Suns.Count)).ToList();
    }

    public void Discard(GalaxyData galaxy) => Release(galaxy);

    // Drops the suns of a galaxy being discarded or freed; no other galaxy's.
    internal static void Release(GalaxyData galaxy)
    {
        SunRegistry.Release(galaxy);
        SunMotion.Reset();
        OrbitMotion.Reset();
    }
}
