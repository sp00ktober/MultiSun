using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Nebula;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Nebula;

[TestClass]
public sealed class SystemSpheresTests : IDisposable
{
    private readonly TestGalaxy _galaxy = new();

    public void Dispose() => _galaxy.Dispose();

    [TestMethod]
    public void ASystemsSpheresAreItsSuns()
    {
        CollectionAssert.AreEqual(new[] { 2, 3 }, SystemSpheres.StarIndices(_galaxy.Host).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 3 }, SystemSpheres.StarIndices(_galaxy.SunA).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 3 }, SystemSpheres.StarIndices(_galaxy.SunB).ToArray());
    }

    [TestMethod]
    public void AnOrdinaryStarsSphereIsItsOwn()
    {
        CollectionAssert.AreEqual(new[] { 1 }, SystemSpheres.StarIndices(_galaxy.Plain).ToArray());
        Check.AreEqual(0, SystemSpheres.StarIndices(null).Count);
    }
}
