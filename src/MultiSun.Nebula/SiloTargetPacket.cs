using System;
using System.Collections.Generic;

namespace MultiSun.Nebula;

// Silo targets as (planet id, silo id, slot) triples: one for a change, or the whole store (Full: it replaces the
// receiver's, even when empty). Request asks the host for the whole store.
public class SiloTargetPacket
{
    public bool Request { get; set; }
    public bool Full { get; set; }
    public int[] Triples { get; set; } = Array.Empty<int>();

    public static SiloTargetPacket Of(IReadOnlyList<(int PlanetId, int SiloId, int Slot)> entries, bool full = false)
    {
        var triples = new int[entries.Count * 3];
        for (var i = 0; i < entries.Count; i++)
        {
            triples[i * 3] = entries[i].PlanetId;
            triples[i * 3 + 1] = entries[i].SiloId;
            triples[i * 3 + 2] = entries[i].Slot;
        }
        return new SiloTargetPacket { Triples = triples, Full = full };
    }

    public IEnumerable<(int PlanetId, int SiloId, int Slot)> Entries()
    {
        for (var i = 0; i + 2 < Triples.Length; i += 3)
            yield return (Triples[i], Triples[i + 1], Triples[i + 2]);
    }
}
