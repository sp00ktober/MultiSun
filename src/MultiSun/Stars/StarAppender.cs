using System;
using System.Collections.Generic;
using System.Linq;
using MultiSun.Suns;

namespace MultiSun.Stars;

// Appends the suns of the source's systems to galaxy.stars and fills the registry; the same indices on every run.
internal static class StarAppender
{
    // Returns the systems made; throws, with the galaxy as it was, when one cannot be made.
    internal static IReadOnlyList<SunSystem> Append(GalaxyData galaxy, ISunSource source, IReadOnlyList<int> hostIds, long tick)
    {
        SunRegistry.Reset(galaxy);
        SunMotion.Reset();
        var generated = galaxy.starCount;
        GeneratedStars.Remember(galaxy, generated);
        var systems = SelectSystems(galaxy, source, hostIds, generated, out var firstIndices);
        if (systems.Count == 0)
        {
            SunRegistry.Complete();
            return Array.Empty<SunSystem>();
        }

        var before = (galaxy.stars, galaxy.starCount, galaxy.astrosData, galaxy.astrosFactory, galaxy.graphNodes);
        try
        {
            return AppendSystems(galaxy, source, tick, systems, firstIndices, generated);
        }
        catch
        {
            // The galaxy stays as it was made, with no systems registered.
            (galaxy.stars, galaxy.starCount, galaxy.astrosData, galaxy.astrosFactory, galaxy.graphNodes) = before;
            SunRegistry.Reset(galaxy);
            SunMotion.Reset();
            throw;
        }
    }

    private static IReadOnlyList<SunSystem> AppendSystems(GalaxyData galaxy, ISunSource source, long tick, List<SourceSystem> systems, IReadOnlyList<int> firstIndices,
        int generated)
    {
        var total = systems.Sum(system => system.Members.Count) + generated;
        var stars = new StarData[total];
        Array.Copy(galaxy.stars, stars, generated);
        var positions = AdoptSuns(galaxy, source, tick, systems, firstIndices, stars);
        GrowAstros(galaxy, total);
        AppendGraph(galaxy, stars, generated);
        galaxy.stars = stars;
        galaxy.starCount = total;
        GeneratedStars.Remember(galaxy, generated);
        return RegisterSystems(galaxy, systems, positions);
    }

    // The source's systems in host order (descending under the test override) and the star index of each one's first sun.
    private static List<SourceSystem> SelectSystems(GalaxyData galaxy, ISunSource source, IReadOnlyList<int> hostIds, int generated,
        out IReadOnlyList<int> firstIndices)
    {
        var systems = source.WideSystems(galaxy, hostIds).ToList();
        foreach (var system in systems)
            if (system.Members.Count < 2 || system.Members.Count > SunRegistry.MaxSuns)
                throw new InvalidOperationException($"The system at star {system.Host.id} has {system.Members.Count} stars; {SunRegistry.MaxSuns} at most, 2 at least.");
        systems = (TestOverrides.ReverseSystemOrder ? systems.OrderByDescending(system => system.Host.id) : systems.OrderBy(system => system.Host.id)).ToList();
        firstIndices = SunIndices.FirstIndices(generated, systems.Select(system => system.Members.Count).ToList(), out var fitting);
        if (fitting < systems.Count)
            throw new InvalidOperationException($"The galaxy would need {generated + systems.Sum(system => system.Members.Count)} stars; at most {SunIndices.MaxStars} fit.");
        return systems;
    }

    // Gives each member its star index and place; returns the suns' positions per system.
    private static List<VectorLF3[]> AdoptSuns(GalaxyData galaxy, ISunSource source, long tick, List<SourceSystem> systems, IReadOnlyList<int> firstIndices, StarData[] stars)
    {
        var positions = new List<VectorLF3[]>();
        for (var systemIndex = 0; systemIndex < systems.Count; systemIndex++)
        {
            var members = systems[systemIndex].Members;
            var sunPositions = new VectorLF3[members.Count];
            source.Positions(systems[systemIndex].Host, tick, sunPositions);
            for (var slot = 0; slot < members.Count; slot++)
                AdoptSun(members[slot], galaxy, systems[systemIndex].Host, firstIndices[systemIndex] + slot, sunPositions[slot], stars);
            positions.Add(sunPositions);
        }
        return positions;
    }

    // Writes the suns' astro slots and fills the registry.
    private static List<SunSystem> RegisterSystems(GalaxyData galaxy, List<SourceSystem> systems, List<VectorLF3[]> positions)
    {
        var result = systems.Select(system => new SunSystem(system.Host, system.Members)).ToList();
        for (var systemIndex = 0; systemIndex < result.Count; systemIndex++)
        {
            for (var slot = 0; slot < result[systemIndex].Suns.Count; slot++)
                SunMotion.WriteAstro(galaxy.astrosData, result[systemIndex].Suns[slot], positions[systemIndex][slot], positions[systemIndex][slot]);
            SunRegistry.Add(result[systemIndex]);
        }
        SunRegistry.Complete();
        return result;
    }

    private static void AdoptSun(StarData sun, GalaxyData galaxy, StarData host, int starIndex, VectorLF3 position, StarData[] stars)
    {
        sun.galaxy = galaxy;
        sun.index = starIndex;
        sun.id = starIndex + 1;
        sun.position = host.position;
        sun.uPosition = position;
        sun.planets = Array.Empty<PlanetData>();
        sun.planetCount = 0;
        sun.hiveAstroOrbits = Enumerable.Range(0, StarData.kMaxDFHiveOrbit).Select(_ => new AstroOrbitData()).ToArray();
        stars[starIndex] = sun;
    }

    private static void GrowAstros(GalaxyData galaxy, int total)
    {
        var needed = (total + 1) * 100;
        if (galaxy.astrosData.Length >= needed)
            return;
        var oldLength = galaxy.astrosData.Length;
        Array.Resize(ref galaxy.astrosData, needed);
        for (var i = oldLength; i < needed; i++)
            galaxy.astrosData[i].uRot.w = galaxy.astrosData[i].uRotNext.w = 1f;
        if (galaxy.astrosFactory != null)
            Array.Resize(ref galaxy.astrosFactory, needed);
    }

    // The suns get nodes without lines, so the preview's graph and its connections stay as generated.
    private static void AppendGraph(GalaxyData galaxy, StarData[] stars, int generated)
    {
        if (galaxy.graphNodes == null || galaxy.graphNodes.Length != generated)
            return;
        var nodes = new StarGraphNode[stars.Length];
        Array.Copy(galaxy.graphNodes, nodes, generated);
        for (var i = generated; i < stars.Length; i++)
            nodes[i] = new StarGraphNode(stars[i]);
        galaxy.graphNodes = nodes;
    }
}
