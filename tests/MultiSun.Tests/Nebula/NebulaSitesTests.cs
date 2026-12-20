using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Nebula;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Nebula;

[TestClass]
public class NebulaSitesTests
{
    [TestMethod]
    public void EverySiteMatchesNebulasIl() => PatchedMethods.AllMatch(NebulaSites.Methods);

    [TestMethod]
    public void NoSiteIsListedTwice() => PatchedMethods.NoneTwice(NebulaSites.Methods);
}
