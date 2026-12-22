using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;
using MultiSun.Nebula;
using NebulaAPI.Networking;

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

    [TestMethod]
    public void AFullPacketReplacesTheStore()
    {
        SiloTargets.Set(4101, 3, 1);
        SiloTargets.Set(4101, 9, 2);
        SiloSync.Apply(SiloTargetPacket.Of(new[] { (4101, 3, 2), (4102, 1, 1) }, full: true));
        Check.AreEqual(2, SiloTargets.Get(4101, 3));
        Check.AreEqual(1, SiloTargets.Get(4102, 1));
        Check.AreEqual(0, SiloTargets.Get(4101, 9));
        Check.AreEqual(2, SiloTargets.Count);
    }

    [TestMethod]
    public void AChangePacketMergesIntoTheStore()
    {
        SiloTargets.Set(4101, 9, 2);
        SiloSync.Apply(SiloTargetPacket.Of(new[] { (4101, 3, 1) }));
        Check.AreEqual(2, SiloTargets.Get(4101, 9));
        Check.AreEqual(2, SiloTargets.Count);
    }

    [TestMethod]
    public void AnEmptyHostStoreIsAnsweredAndClearsTheClient()
    {
        var host = new Connection();
        SiloSync.Handle(new SiloTargetPacket { Request = true }, host, isServer: true);
        Check.AreEqual(1, host.Sent.Count);
        var reply = host.Sent[0];
        Check.IsTrue(reply.Full);
        Check.AreEqual(0, reply.Entries().Count());

        SiloTargets.Set(4101, 3, 1);
        SiloSync.Handle(reply, new Connection(), isServer: false);
        Check.AreEqual(0, SiloTargets.Count);
    }

    [TestMethod]
    public void AClientIgnoresARequest()
    {
        var connection = new Connection();
        SiloSync.Handle(new SiloTargetPacket { Request = true }, connection, isServer: false);
        Check.AreEqual(0, connection.Sent.Count);
    }

    private sealed class Connection : INebulaConnection
    {
        public List<SiloTargetPacket> Sent { get; } = new();
        public bool IsAlive => true;
        public int Id => 1;
        public EConnectionStatus ConnectionStatus { get; set; }
        public void SendPacket<T>(T packet) where T : class, new() => Sent.Add((SiloTargetPacket)(object)packet);
        public void SendRawPacket(byte[] rawData) { }
        public bool Equals(INebulaConnection other) => ReferenceEquals(this, other);
    }
}
