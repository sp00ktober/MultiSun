using System;
using System.Collections.Generic;
using MultiSun.Suns;
using UnityEngine;

namespace MultiSun.Dyson;

// What the receivers of one planet read for one tick: each sun's local direction, the angular size of its sphere, the
// sphere's output, and the capacity the receivers took from it. Built by the first receiver of the tick, read-only afterwards
// except Capacity.
internal sealed class ReceiverSnapshot
{
    public long Tick;
    public int Count;
    public readonly int[] Slots = new int[SunRegistry.MaxSuns];             // the sun's index in its system
    public readonly Vector3[] Directions = new Vector3[SunRegistry.MaxSuns]; // planet frame, unit, toward the sun
    public readonly float[] SphereSizes = new float[SunRegistry.MaxSuns];     // sphere gross radius / distance to the sun
    public readonly DysonSphere[] Spheres = new DysonSphere[SunRegistry.MaxSuns];
    public readonly long[] Outputs = new long[SunRegistry.MaxSuns];          // the sphere's generation this tick (set before requests)
    public readonly long[] Capacities = new long[SunRegistry.MaxSuns];       // the receivers' shares, summed (Interlocked)
}

internal static class ReceiverSnapshots
{
    private static readonly Dictionary<int, ReceiverSnapshot> ByPlanet = new();
    private static readonly object Lock = new();
    [ThreadStatic] private static SunView[] _views;

    // Forgets every frame (a new galaxy: planet ids and ticks repeat).
    public static void Reset()
    {
        lock (Lock)
            ByPlanet.Clear();
    }

    internal static int Count
    {
        get
        {
            lock (Lock)
                return ByPlanet.Count;
        }
    }

    // The frame of the planet's tick, built when missing; null for planets of ordinary stars.
    public static ReceiverSnapshot GetOrBuild(PlanetFactory factory)
    {
        var system = Spheres.SystemOf(factory);
        if (system == null)
            return null;
        var planet = factory.planet;
        var tick = GameMain.gameTick;
        lock (Lock)
        {
            if (ByPlanet.TryGetValue(planet.id, out var snapshot) && snapshot.Tick == tick)
                return snapshot;
            snapshot = Build(planet, system, tick);
            ByPlanet[planet.id] = snapshot;
            return snapshot;
        }
    }

    // The frame the receivers filled this tick, or null.
    public static ReceiverSnapshot Latest(PlanetFactory factory)
    {
        if (Spheres.SystemOf(factory) == null)
            return null;
        lock (Lock)
            return ByPlanet.TryGetValue(factory.planet.id, out var snapshot) && snapshot.Tick == GameMain.gameTick ? snapshot : null;
    }

    // The newest frame of the planet whatever its tick, for readers between ticks (the dashboard); null for ordinary stars.
    public static ReceiverSnapshot Last(PlanetFactory factory)
    {
        if (Spheres.SystemOf(factory) == null)
            return null;
        lock (Lock)
            return ByPlanet.TryGetValue(factory.planet.id, out var snapshot) ? snapshot : null;
    }

    private static ReceiverSnapshot Build(PlanetData planet, SunSystem system, long tick)
    {
        var views = _views ??= new SunView[SunRegistry.MaxSuns];
        var count = SunViews.Get(planet, views);
        var snapshot = new ReceiverSnapshot { Tick = tick, Count = count };
        for (var i = 0; i < count; i++)
        {
            var view = views[i];
            var sphere = Spheres.Of(view.Star);
            var distance = (view.Star.uPosition - planet.uPosition).magnitude;
            snapshot.Slots[i] = system.IndexOf(view.Star);
            snapshot.Directions[i] = Maths.QInvRotate(planet.runtimeRotation, new Vector3((float)view.Direction.x, (float)view.Direction.y, (float)view.Direction.z));
            snapshot.Spheres[i] = sphere;
            snapshot.Outputs[i] = sphere?.energyGenCurrentTick ?? 0;
            snapshot.SphereSizes[i] = sphere != null && distance > 0 ? (float)(sphere.grossRadius / distance) : 0f;
        }
        return snapshot;
    }
}
