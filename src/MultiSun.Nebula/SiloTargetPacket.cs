using System;
using System.Collections.Generic;

namespace MultiSun.Nebula;

// Silo targets as (planet id, silo id, slot) triples: one for a change, all of them for a joining peer. Request asks
// the host for all of them.
public class SiloTargetPacket
{
    public bool Request { get; set; }
    public int[] Triples { get; set; } = Array.Empty<int>();

    public static SiloTargetPacket Of(IReadOnlyList<(int PlanetId, int SiloId, int Slot)> entries)
    {
        var triples = new int[entries.Count * 3];
        for (var i = 0; i < entries.Count; i++)
        {
            triples[i * 3] = entries[i].PlanetId;
            triples[i * 3 + 1] = entries[i].SiloId;
            triples[i * 3 + 2] = entries[i].Slot;
        }
        return new SiloTargetPacket { Triples = triples };
    }

    public IEnumerable<(int PlanetId, int SiloId, int Slot)> Entries()
    {
        for (var i = 0; i + 2 < Triples.Length; i += 3)
            yield return (Triples[i], Triples[i + 1], Triples[i + 2]);
    }
}
