using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Lighting;

namespace MultiSun.Tests.Lighting;

[TestClass]
public class KeptShadersTests
{
    [TestMethod]
    public void AKeptShaderCountsOnlyWithItsPinnedIdentity()
    {
        Check.IsTrue(KeptShaders.Matches("Standard", "b5ccd5d3c4736d7c"));
        Check.IsFalse(KeptShaders.Matches("Standard", "0000000000000000"));
        Check.IsFalse(KeptShaders.Matches("Game/Other", "b5ccd5d3c4736d7c"));
    }

    [TestMethod]
    public void EveryKeptShaderIsPinnedToAnIdentity()
    {
        foreach (var (name, identity) in KeptShaders.Identities)
            Check.IsTrue(Regex.IsMatch(identity, "^[0-9a-f]{16}$"), name);
    }
}
