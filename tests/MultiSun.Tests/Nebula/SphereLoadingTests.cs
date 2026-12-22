using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Nebula;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Nebula;

[TestClass]
public sealed class SphereLoadingTests : IDisposable
{
    private readonly TestGalaxy _galaxy = new();

    public SphereLoadingTests() => SphereLoading.Reset();

    public void Dispose()
    {
        SphereLoading.Reset();
        _galaxy.Dispose();
    }

    private static readonly int[] Plain = { 1 };
    private static readonly int[] Wide = { 2, 3 };

    [TestMethod]
    public void UnloadForgetsTheQueuedSpheres()
    {
        SphereLoading.QueueMissing(_galaxy.Host);
        var spheres = new DysonSphere[4];
        spheres[2] = new DysonSphere();
        CollectionAssert.AreEqual(new[] { 2 }, SphereLoading.DropOutside(spheres, Plain).ToArray());
        Check.IsNull(spheres[2]);
        Check.AreEqual(-1, SphereLoading.NextPending(Wide));
    }

    [TestMethod]
    public void UnloadKeepsTheViewedSystemsSpheres()
    {
        var spheres = new DysonSphere[4];
        spheres[1] = new DysonSphere();
        spheres[3] = new DysonSphere();
        CollectionAssert.AreEqual(new[] { 1 }, SphereLoading.DropOutside(spheres, Wide).ToArray());
        Check.IsNotNull(spheres[3]);
    }

    [TestMethod]
    public void OnlyTheViewedSystemsSpheresAreRequested()
    {
        SphereLoading.QueueMissing(_galaxy.Host);
        Check.AreEqual(-1, SphereLoading.NextPending(Plain));
        SphereLoading.QueueMissing(_galaxy.Host);
        Check.AreEqual(2, SphereLoading.NextPending(Wide));
        Check.AreEqual(3, SphereLoading.NextPending(Wide));
    }

    [TestMethod]
    public void TheStarmapAsksForEverySunOfAFocusedHostOnce()
    {
        var spheres = new DysonSphere[4];
        CollectionAssert.AreEqual(Wide, SphereLoading.TakeUnqueried(_galaxy.Host, spheres).ToArray());
        Check.AreEqual(0, SphereLoading.TakeUnqueried(_galaxy.Host, spheres).Count);
    }

    [TestMethod]
    public void TheStarmapSkipsSunsThatHaveASphere()
    {
        var spheres = new DysonSphere[4];
        spheres[2] = new DysonSphere();
        CollectionAssert.AreEqual(new[] { 3 }, SphereLoading.TakeUnqueried(_galaxy.Host, spheres).ToArray());
    }

    [TestMethod]
    public void TheStarmapLeavesAnOrdinaryStarAndASunToNebula()
    {
        var spheres = new DysonSphere[4];
        Check.AreEqual(0, SphereLoading.TakeUnqueried(_galaxy.Plain, spheres).Count);
        Check.AreEqual(0, SphereLoading.TakeUnqueried(_galaxy.SunA, spheres).Count);
        Check.AreEqual(0, SphereLoading.TakeUnqueried(null, spheres).Count);
    }

    [TestMethod]
    public void AnUnloadedSunIsAskedForAgain()
    {
        var spheres = new DysonSphere[4];
        SphereLoading.TakeUnqueried(_galaxy.Host, spheres);
        spheres[2] = new DysonSphere();
        spheres[3] = new DysonSphere();
        SphereLoading.DropOutside(spheres, Plain);
        CollectionAssert.AreEqual(Wide, SphereLoading.TakeUnqueried(_galaxy.Host, spheres).ToArray());
    }
}
