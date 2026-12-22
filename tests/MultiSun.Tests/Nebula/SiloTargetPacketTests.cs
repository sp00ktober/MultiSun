using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Nebula;
using MultiSun.Tests.Support;

namespace MultiSun.Tests.Nebula;

[TestClass]
public sealed class SiloTargetPacketTests : IDisposable
{
    public SiloTargetPacketTests() => SiloTargets.Reset();

    public void Dispose() => SiloTargets.Reset();

    [TestMethod]
    public void APacketKeepsEveryEntryInOrder()
    {
        var entries = new[] { (4101, 3, 1), (4102, 12, 2), (-5, 0, 3) };
        var packet = SiloTargetPacket.Of(entries);
        CollectionAssert.AreEqual(entries, packet.Entries().ToArray());
        Check.AreEqual(9, packet.Triples.Length);
    }

    [TestMethod]
    public void ARequestHasNoEntriesAndSurvivesTheSerializer()
    {
        var received = NebulaSerializer.RoundTrip(new SiloTargetPacket { Request = true });
        Check.IsNotNull(received);
        Check.IsTrue(received.Request);
        Check.AreEqual(0, received.Entries().Count());
    }

    [TestMethod]
    public void TheFullFlagSurvivesTheSerializer()
    {
        var received = NebulaSerializer.RoundTrip(SiloTargetPacket.Of(new[] { (4101, 3, 1) }, full: true));
        Check.IsTrue(received.Full);
        Check.IsFalse(NebulaSerializer.RoundTrip(SiloTargetPacket.Of(new[] { (4101, 3, 1) })).Full);
    }

    [TestMethod]
    public void AnEmptyOrCutPacketHasNoEntries()
    {
        Check.AreEqual(0, new SiloTargetPacket().Entries().Count());
        Check.AreEqual(1, new SiloTargetPacket { Triples = new[] { 1, 2, 3, 4, 5 } }.Entries().Count());
    }

    // Through Nebula's own serializer and the registered processor, as a client receives it.
    [TestMethod]
    public void ThePacketSurvivesNebulasSerializerAndItsProcessorApplies()
    {
        NebulaSerializer.RoundTripThroughProcessors(SiloTargetPacket.Of(new[] { (4101, 3, 1), (4102, 12, 2) }), typeof(SiloTargetPacket).Assembly);
        Check.AreEqual(1, SiloTargets.Get(4101, 3));
        Check.AreEqual(2, SiloTargets.Get(4102, 12));
    }
}
