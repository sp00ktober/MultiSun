namespace MultiSun.Scenarios.Tests;

// The report text as the probe writes it (SystemReport in MultiSun.NebulaProbe).
[TestClass]
public class ReportTests
{
    private const string Sample = """
        system host=7 suns=7,41
        host 3 sphere=no hives=0
        sun 7 sphere=yes orbits=2 radii=3000,4500 layers=2 sails=20 rockets=1 bullets=3[2900.5..4400] undrawn=0 hives=2 pos=1,2,3 drift=0.5
        detail 7 0.10:2900.5:110 0.55:4400:60 0.90:3010:20
        export 7 90
        at 1000000 7 10,20,30
        sun 41 sphere=yes orbits=0 radii= layers=0 sails=0 rockets=0 bullets=0 undrawn=0 hives=1 pos=4,5,6 drift=1.5
        detail 41
        plain 9 bullets=2[100..105] radii=100,200
        silo 103 1 slot=1
        ejector 103 1 code=34
        tick 120
        """ + "\n";

    private static readonly Report Report = new(Sample);

    [TestMethod]
    public void SunLinesAreThoseStartingWithSun() => CollectionAssert.AreEqual(new[] { 7, 41 }, Report.SunLines.Select(line => Report.Integer(line.Split(' ')[1])).ToArray());

    [TestMethod]
    public void StableKeepsWhatPeersShare()
    {
        var stable = Report.Stable();
        CollectionAssert.Contains(stable.ToList(), "sun 7 sphere=yes orbits=2 radii=3000,4500 layers=2 hives=2");
        CollectionAssert.Contains(stable.ToList(), "silo 103 1 slot=1");
        Assert.IsFalse(stable.Any(line => line.Contains("rockets") || line.StartsWith("ejector", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void FieldIsTheValueOfAKey() => Assert.AreEqual("0.5", Report.Field(Report.SunLines[0], "drift"));

    [TestMethod]
    public void MissingFieldThrows() => Assert.Throws<FormatException>(() => Report.Field("sun 7", "drift"));

    [TestMethod]
    public void BulletEndsAreTheClosestAndFurthest() => CollectionAssert.AreEqual(new[] { 2900.5, 4400 }, Report.BulletEnds(Report.SunLines[0]).ToArray());

    [TestMethod]
    public void NoBulletsHaveNoEnds() => Assert.IsEmpty(Report.BulletEnds(Report.SunLines[1]));

    [TestMethod]
    public void WorstEndErrorIsAgainstTheNearestOrbit() =>
        Assert.AreEqual(0.0333, Report.WorstEndError(Report.SunLines[0]), 0.001, "100 of 3000 at the far end of the near orbit");

    [TestMethod]
    public void SailsCarryProgressAndEnd()
    {
        var sails = Report.Sails("7");
        Assert.HasCount(3, sails);
        Assert.AreEqual((0.55, 4400.0, 60), sails[1]);
        Assert.IsEmpty(Report.Sails("41"));
    }

    [TestMethod]
    public void ExportTickIsTheStarsOwn()
    {
        Assert.AreEqual(90, Report.ExportTick("7"));
        Assert.Throws<InvalidOperationException>(() => Report.ExportTick("41"));
    }

    [TestMethod]
    public void EjectorLinesAreListed() => CollectionAssert.AreEqual(new[] { "ejector 103 1 code=34" }, Report.EjectorLines.ToArray());

    [TestMethod]
    public void ShapeIgnoresWhatDependsOnTiming()
    {
        var stable = Report.StableShape("shape 7 layers=2 nodes=24 built=5 frames=60 shells=40 cells=100 sails=20\n");
        CollectionAssert.AreEqual(new[] { "shape 7 layers=2 nodes=24 frames=60 shells=40" }, stable.ToArray());
    }
}
