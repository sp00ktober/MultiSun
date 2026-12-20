using System;

namespace MultiSun.Nebula;

internal static class NebulaTypes
{
    // Nebula's types are looked up by name: its patch classes are internal, and a rename must fail loudly at start.
    internal static Type Find(string assembly, string name) =>
        Type.GetType($"{name}, {assembly}") ?? throw new TypeLoadException($"{name} is not in {assembly}");
}
