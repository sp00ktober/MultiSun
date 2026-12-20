using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Nebula;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Nebula;

[TestClass]
public class SphereTickPacketTests
{
    [TestMethod]
    public void ASphereTickSurvivesTheSerializer()
    {
        var received = NebulaSerializer.RoundTrip(new SphereTickPacket { StarIndex = 41, Tick = 5_000_000_000 });
        Check.AreEqual(41, received.StarIndex);
        Check.AreEqual(5_000_000_000, received.Tick);
    }
}
