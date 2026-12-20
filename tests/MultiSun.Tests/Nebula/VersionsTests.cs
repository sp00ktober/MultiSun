using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Nebula;

namespace MultiSun.Tests.Nebula;

[TestClass]
public class VersionsTests
{
    [TestMethod]
    public void VersionsMustMatchExactly()
    {
        Check.IsTrue(Versions.Same(Versions.Compose("0.1.0"), Versions.Compose("0.1.0")));
        Check.IsFalse(Versions.Same(Versions.Compose("0.1.0"), Versions.Compose("0.1.1")));
        Check.IsFalse(Versions.Same(Versions.Compose("0.1.0"), "0.1.0"));
    }
}
