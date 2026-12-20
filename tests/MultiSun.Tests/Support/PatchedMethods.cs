using System;
using System.Collections.Generic;
using System.Linq;
using MultiSun.DarkFog;

namespace MultiSun.Tests.Support;

// The checks of a table of hive-read sites against the IL of the assembly it names.
internal static class PatchedMethods
{
    public static void AllMatch(IEnumerable<SystemHivePatches.PatchedMethod> methods)
    {
        var failures = new List<string>();
        foreach (var site in methods)
        {
            try
            {
                var method = site.Resolve();
                Check.IsNotNull(method, $"{site.Type.Name}.{site.Method} not found");
                HiveReadRewriter.Apply(IlReader.Read(method), method, site.Reads);
            }
            catch (Exception exception)
            {
                failures.Add($"{site.Type.Name}.{site.Method}: {exception.Message}");
            }
        }
        Check.AreEqual(0, failures.Count, string.Join("\n", failures));
    }

    public static void NoneTwice(IEnumerable<SystemHivePatches.PatchedMethod> methods)
    {
        var resolved = methods.Select(site => site.Resolve()).ToList();
        Check.AreEqual(resolved.Count, resolved.Distinct().Count());
    }
}
