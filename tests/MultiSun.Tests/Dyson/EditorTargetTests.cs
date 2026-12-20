using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Dyson;

[TestClass]
public sealed class EditorTargetTests : IDisposable
{
    private readonly TestGalaxy _galaxy = new();

    public void Dispose() => _galaxy.Dispose();

    [TestMethod]
    public void EditorOpensOnTheRequestedSunOfItsSystemOnce()
    {
        var system = SunRegistry.Systems.Single();
        EditorTarget.Set(_galaxy.SunB);
        Check.AreSame(_galaxy.SunB, EditorTarget.Take(system));
        Check.IsNull(EditorTarget.Take(system));
        EditorTarget.Set(_galaxy.Plain);
        Check.IsNull(EditorTarget.Take(system));
    }
}
