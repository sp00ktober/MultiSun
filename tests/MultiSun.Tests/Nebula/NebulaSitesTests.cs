using System.Collections.Generic;
using System.Linq;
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

    [TestMethod]
    public void EverySiteFindsItsType()
    {
        var failed = new List<string>();
        NebulaSites.Resolve(NebulaSites.Sites, failed.Add);
        Check.AreEqual(0, failed.Count, string.Join("\n", failed));
    }

    [TestMethod]
    public void ASiteWithAMissingTypeFailsAloneAndNamesItself()
    {
        var sites = NebulaSites.Sites.Append(new NebulaSites.Site("NebulaPatcher", "NebulaPatcher.Renamed", "Run", _ => default)).ToArray();
        var failed = new List<string>();
        var found = NebulaSites.Resolve(sites, failed.Add);
        Check.AreEqual(NebulaSites.Sites.Length, found.Count);
        Check.AreEqual(1, failed.Count);
        StringAssert.Contains(failed[0], "NebulaPatcher.Renamed.Run");
    }
}
