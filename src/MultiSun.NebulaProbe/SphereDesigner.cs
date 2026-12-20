using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace MultiSun.NebulaProbe;

// A Dyson sphere as the editor makes one, built up by the game's own construction calls (what the sandbox's auto construct does).
internal static class SphereDesigner
{
    private const int Corners = 12, GuardLimit = 100000, OpenNodes = 9, SailOrbits = 3, SailsPerOrbit = 400;

    // The sphere of the sun at slot: layers with nodes, frames between neighbours and a shell on every face, the last layer's
    // nodes left open for rockets, and sail orbits with sails in them.
    internal static string Design(int slot)
    {
        var sun = BirthSystem.Get().Suns[slot];
        var sphere = GameMain.data.CreateDysonSphere(sun.index);
        var layerCount = Math.Max(2, 1 + slot);
        var text = new StringBuilder();
        for (var i = 0; i < layerCount; i++)
        {
            var layer = i == 0 ? sphere.layersIdBased[1] ?? AddLayer(sphere, 1f, 0f, 0f) : AddLayer(sphere, 1f - 0.18f * i, 40f * i, 60f * i);
            var open = i == layerCount - 1 ? OpenNodes : 0;
            text.Append($"layer {layer.id} r={layer.orbitRadius} {BuildIcosahedron(sphere, layer, open)}\n");
        }
        text.Append(AddSails(sphere, sun, slot));
        sphere.needRecalculatePower = true;
        return text.ToString();
    }

    private static DysonSphereLayer AddLayer(DysonSphere sphere, float share, float incline, float yaw)
    {
        var radius = Mathf.Round(sphere.defOrbitRadius * share / 100f) * 100f;
        if (!sphere.QueryLayerRadius(ref radius, out var speed))
        {
            throw new InvalidOperationException($"no room for a layer at {radius}");
        }
        return sphere.AddLayer(radius, Quaternion.Euler(0f, -yaw, -incline), speed);
    }

    private static string BuildIcosahedron(DysonSphere sphere, DysonSphereLayer layer, int open)
    {
        var goldenRatio = (1f + Mathf.Sqrt(5f)) / 2f;
        var corners = new[]
        {
            new Vector3(0, 1, goldenRatio), new Vector3(0, -1, goldenRatio), new Vector3(0, 1, -goldenRatio), new Vector3(0, -1, -goldenRatio),
            new Vector3(1, goldenRatio, 0), new Vector3(-1, goldenRatio, 0), new Vector3(1, -goldenRatio, 0), new Vector3(-1, -goldenRatio, 0),
            new Vector3(goldenRatio, 0, 1), new Vector3(-goldenRatio, 0, 1), new Vector3(goldenRatio, 0, -1), new Vector3(-goldenRatio, 0, -1)
        };
        var nodes = corners.Select(corner => layer.NewDysonNode(1, corner.normalized * layer.orbitRadius)).ToArray();
        var edges = Edges(corners);
        foreach (var (first, second) in edges)
        {
            layer.NewDysonFrame(1, nodes[first], nodes[second], false);
        }
        var faces = AddShells(layer, nodes, edges);
        Construct(sphere, layer, nodes, open);
        return $"nodes={layer.nodeCount} frames={layer.frameCount} faces={faces}/{layer.shellCount}";
    }

    // The pairs of corners one edge apart (the edge of this icosahedron is 2 long).
    private static HashSet<(int, int)> Edges(Vector3[] corners)
    {
        var edges = new HashSet<(int, int)>();
        for (var i = 0; i < Corners; i++)
        {
            for (var j = i + 1; j < Corners; j++)
            {
                if (Mathf.Abs((corners[i] - corners[j]).magnitude - 2f) < 0.01f)
                {
                    edges.Add((i, j));
                }
            }
        }
        return edges;
    }

    // A shell on every triangle of edges; returns how many the game accepted.
    private static int AddShells(DysonSphereLayer layer, int[] nodes, HashSet<(int, int)> edges)
    {
        var faces = 0;
        for (var i = 0; i < Corners; i++)
        {
            for (var j = i + 1; j < Corners; j++)
            {
                for (var k = j + 1; k < Corners; k++)
                {
                    if (edges.Contains((i, j)) && edges.Contains((j, k)) && edges.Contains((i, k)))
                    {
                        faces += layer.NewDysonShell(1, new List<int> { nodes[i], nodes[j], nodes[k] }) > 0 ? 1 : 0;
                    }
                }
            }
        }
        return faces;
    }

    // Built up like auto construct does, from the first node; the last `open` nodes wait for rockets. The first half of the built
    // nodes also get their cells; the sails fill the rest.
    private static void Construct(DysonSphere sphere, DysonSphereLayer layer, int[] nodes, int open)
    {
        var built = Corners - open;
        for (var i = 0; i < built; i++)
        {
            var node = layer.nodePool[nodes[i]];
            for (var guard = 0; guard < GuardLimit && node.spReqOrder > 0; guard++)
            {
                sphere.OrderConstructSp(node);
                sphere.ConstructSp(node);
            }
            for (var guard = 0; guard < GuardLimit && i < built / 2 && node.cpReqOrder > 0; guard++)
            {
                node.cpOrdered++;
                node.ConstructCp();
            }
        }
    }

    // Sail orbits of the sphere, each with sails, as a swarm of ejector launches would leave it.
    private static string AddSails(DysonSphere sphere, StarData sun, int slot)
    {
        var swarm = sphere.swarm;
        var orbitIds = new List<int>();
        for (var i = 0; i < SailOrbits; i++)
        {
            var radius = Mathf.Round(sphere.defOrbitRadius * (1.25f + 0.15f * i) / 100f) * 100f;
            orbitIds.Add(swarm.NewOrbit(radius, Quaternion.Euler(30f * i + 10f * slot, 0f, 25f * i)));
        }
        foreach (var orbitId in orbitIds)
        {
            SailBullets.AddRing(swarm, orbitId, sun.uPosition, swarm.orbits[orbitId].radius, SailsPerOrbit);
        }
        return $"orbits {string.Join(",", orbitIds)}";
    }
}
