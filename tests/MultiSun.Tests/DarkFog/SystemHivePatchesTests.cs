using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.DarkFog;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.DarkFog;

[TestClass]
public class SystemHivePatchesTests
{
    [TestMethod]
    public void EverySiteMatchesTheGamesIl() => PatchedMethods.AllMatch(SystemHivePatches.Methods);

    [TestMethod]
    public void NoSiteIsListedTwice() => PatchedMethods.NoneTwice(SystemHivePatches.Methods);
}
