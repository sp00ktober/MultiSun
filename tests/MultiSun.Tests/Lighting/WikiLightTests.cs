using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Lighting;
using UnityEngine;

namespace MultiSun.Tests.Lighting;

[TestClass]
public class WikiLightTests
{
    [TestMethod]
    public void WikiSetsOnlySunZero()
    {
        var entries = new[] { new Vector4(0, 1, 0, 1), new Vector4(1, 0, 0, 0.3f) };
        var set = WikiLight.WithSun0(entries, new Vector4(0, 0, 1, 1));
        Check.AreEqual(new Vector4(0, 0, 1, 1), set[0]);
        Check.AreEqual(entries[1], set[1]);
        Check.AreEqual(new Vector4(0, 1, 0, 1), entries[0]);
    }
}
