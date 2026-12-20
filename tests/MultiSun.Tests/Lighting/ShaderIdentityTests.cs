using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Lighting;

namespace MultiSun.Tests.Lighting;

[TestClass]
public class ShaderIdentityTests
{
    [TestMethod]
    public void HashIsSixteenHexDigitsAndStable()
    {
        var hash = ShaderIdentity.Hash(new[] { "name A", "prop _Color Color 0" });
        Check.IsTrue(Regex.IsMatch(hash, "^[0-9a-f]{16}$"));
        Check.AreEqual(hash, ShaderIdentity.Hash(new[] { "name A", "prop _Color Color 0" }));
    }

    [TestMethod]
    public void AnyChangedPartChangesIt()
    {
        var hash = ShaderIdentity.Hash(new[] { "name A", "prop _Color Color 0" });
        Check.AreNotEqual(hash, ShaderIdentity.Hash(new[] { "name A", "prop _Color Vector 0" }));
        Check.AreNotEqual(hash, ShaderIdentity.Hash(new[] { "prop _Color Color 0", "name A" }));
        Check.AreNotEqual(hash, ShaderIdentity.Hash(new[] { "name A" }));
    }

    [TestMethod]
    public void PartsAreNotRunTogether()
    {
        Check.AreNotEqual(ShaderIdentity.Hash(new[] { "ab", "c" }), ShaderIdentity.Hash(new[] { "a", "bc" }));
    }
}
