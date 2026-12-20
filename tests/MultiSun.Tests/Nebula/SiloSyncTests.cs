using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Nebula;

namespace MultiSun.Tests.Nebula;

[TestClass]
public sealed class SiloSyncTests : IDisposable
{
    public SiloSyncTests() => SiloTargets.Reset();

    public void Dispose() => SiloTargets.Reset();

    [TestMethod]
    public void ThePacketOfTheStoreRebuildsTheStore()
    {
        SiloTargets.Set(4101, 3, 1);
        SiloTargets.Set(4101, 5, 2);
        var packet = SiloTargetPacket.Of(SiloTargets.All());
        SiloTargets.Reset();
        SiloSync.Apply(packet);
        Check.AreEqual(1, SiloTargets.Get(4101, 3));
        Check.AreEqual(2, SiloTargets.Get(4101, 5));
        Check.AreEqual(2, SiloTargets.Count);
    }

    [TestMethod]
    public void AReceivedPacketIsNotSentBack()
    {
        var sent = 0;
        void Count(int planet, int silo, int slot) => sent++;
        SiloTargets.Changed += Count;
        try
        {
            SiloSync.Apply(SiloTargetPacket.Of(new[] { (4101, 3, 1) }));
            Check.AreEqual(0, sent);
            SiloTargets.Set(4101, 4, 1);
            Check.AreEqual(1, sent);
        }
        finally
        {
            SiloTargets.Changed -= Count;
        }
    }

    [TestMethod]
    public void ASlotZeroPacketClearsATarget()
    {
        SiloTargets.Set(4101, 3, 1);
        SiloSync.Apply(SiloTargetPacket.Of(new[] { (4101, 3, 0) }));
        Check.AreEqual(0, SiloTargets.Get(4101, 3));
        Check.AreEqual(0, SiloTargets.Count);
    }
}
