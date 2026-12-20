using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Lighting;
using MultiSun.Suns;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Lighting;

[TestClass]
public class PseudoSunTests
{
    [TestCleanup]
    public void Cleanup() => SunRegistry.Reset(null);

    [TestMethod]
    public void OrdinaryStarKeepsItself()
    {
        var star = TestGalaxy.StarAt(9, 0, 2f);
        Check.AreSame(star, PseudoSun.BrightestAt(star, new VectorLF3(0, 0, GalaxyData.AU)));
        Check.AreEqual(star.uPosition, PseudoSun.BlendPosition(star));
    }

    [TestMethod]
    public void HostTakesTheSunBrightestAtThePlayer()
    {
        var (host, dim, bright) = TestGalaxy.DimAndBright();
        Check.AreSame(bright, PseudoSun.BrightestAt(host, new VectorLF3(GalaxyData.AU, 0, 0)));
        Check.AreSame(dim, PseudoSun.BrightestAt(host, new VectorLF3(-GalaxyData.AU, 0, 0))); // 1 AU from dim (1), 3 AU from bright (0.44)
    }

    [TestMethod]
    public void NearASunItIsTheBrightestEvenWhenTheOtherIsLuminous()
    {
        var (host, dim, bright) = TestGalaxy.DimAndBright();
        bright.luminosity = 100f;
        Check.AreSame(dim, PseudoSun.BrightestAt(host, dim.uPosition + new VectorLF3(1000, 0, 0)));
    }

    [TestMethod]
    public void SunsStayWhereTheyAreAndTheHostLeavesTheBlend()
    {
        var (host, dim, bright) = TestGalaxy.DimAndBright();
        Check.AreEqual(dim.uPosition, PseudoSun.BlendPosition(dim));
        Check.AreEqual(bright.uPosition, PseudoSun.BlendPosition(bright));
        Check.IsTrue(PseudoSun.BlendPosition(host).x > 1e14);
    }

    [TestMethod]
    public void TheGamesMethodMatchesTheRewrite()
    {
        var method = typeof(SectorModel).GetMethod("CalcGlobalSunLight", BindingFlags.Instance | BindingFlags.NonPublic);
        Check.IsNotNull(method);
        var code = PseudoSun.Rewrite(IlReader.Read(method)).ToList();
        Check.AreEqual(2, code.Count(i => i.operand is MethodInfo { Name: "BlendPosition" }));
        Check.AreEqual(2, code.Count(i => i.operand is MethodInfo { Name: "BrightestAtPlayer" }));
    }
}
