using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Dyson;

namespace MultiSun.Tests.Dyson;

[TestClass]
public class SiloTargetsTests
{
    [TestInitialize]
    public void Init() => SiloTargets.Reset();

    [TestCleanup]
    public void Cleanup() => SiloTargets.Reset();

    [TestMethod]
    public void DefaultIsSlotZero() => Check.AreEqual(0, SiloTargets.Get(10101, 3));

    [TestMethod]
    public void TargetsAreKeptPerPlanetAndSilo()
    {
        SiloTargets.SetSilently(10101, 3, 1);
        SiloTargets.SetSilently(10101, 4, 2);
        SiloTargets.SetSilently(10201, 3, 3);
        Check.AreEqual(1, SiloTargets.Get(10101, 3));
        Check.AreEqual(2, SiloTargets.Get(10101, 4));
        Check.AreEqual(3, SiloTargets.Get(10201, 3));
        Check.AreEqual(0, SiloTargets.Get(10201, 4));
    }

    [TestMethod]
    public void SlotZeroRemovesTheEntry()
    {
        SiloTargets.SetSilently(10101, 3, 1);
        Check.IsTrue(SiloTargets.SetSilently(10101, 3, 0));
        Check.AreEqual(0, SiloTargets.Count);
        Check.IsFalse(SiloTargets.SetSilently(10101, 3, 0));
    }

    [TestMethod]
    public void SetRaisesChangedAndApplyDoesNot()
    {
        var seen = new List<(int, int, int)>();
        void Handler(int planet, int silo, int slot) => seen.Add((planet, silo, slot));
        SiloTargets.Changed += Handler;
        try
        {
            SiloTargets.SetSilently(1, 1, 1);
            SiloTargets.Set(1, 2, 2);
            SiloTargets.Set(1, 2, 2);
        }
        finally
        {
            SiloTargets.Changed -= Handler;
        }
        CollectionAssert.AreEqual(new[] { (1, 2, 2) }, seen);
    }

    [TestMethod]
    public void TextRoundTrips()
    {
        SiloTargets.SetSilently(10101, 3, 1);
        SiloTargets.SetSilently(20301, 12, 3);
        var text = SiloTargets.Format();
        SiloTargets.Reset();
        Check.IsTrue(SiloTargets.Parse(text, out var skipped));
        Check.AreEqual(0, skipped);
        Check.AreEqual(1, SiloTargets.Get(10101, 3));
        Check.AreEqual(3, SiloTargets.Get(20301, 12));
        Check.AreEqual(2, SiloTargets.Count);
    }

    [TestMethod]
    public void WrongHeaderIsRefused()
    {
        SiloTargets.SetSilently(1, 1, 1);
        Check.IsFalse(SiloTargets.Parse("something else\n1 1 2\n", out _));
        Check.AreEqual(1, SiloTargets.Get(1, 1));
    }

    [TestMethod]
    public void BadLinesAreSkippedAndCounted()
    {
        Check.IsTrue(SiloTargets.Parse(SiloTargets.Header + "\n1 1 2\nx y z\n1 2\n3 4 0\n", out var skipped));
        Check.AreEqual(3, skipped);
        Check.AreEqual(2, SiloTargets.Get(1, 1));
        Check.AreEqual(1, SiloTargets.Count);
    }

    [TestMethod]
    public void SidecarRoundTripsThroughTheFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "silotargets-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var save = Path.Combine(dir, "game.dsv");
            SiloTargets.SetSilently(10101, 3, 1);
            SiloTargets.SetSilently(10102, 7, 2);
            SiloTargets.Save(save);
            Check.IsTrue(File.Exists(save + ".msdyson"));
            SiloTargets.Reset();
            Check.IsTrue(SiloTargets.Load(save, out _));
            Check.AreEqual(1, SiloTargets.Get(10101, 3));
            Check.AreEqual(2, SiloTargets.Get(10102, 7));
            // A save without targets drops its sidecar; a save without a sidecar loads empty.
            SiloTargets.Reset();
            SiloTargets.Save(save);
            Check.IsFalse(File.Exists(save + ".msdyson"));
            SiloTargets.SetSilently(1, 1, 1);
            Check.IsFalse(SiloTargets.Load(save, out _));
            Check.AreEqual(0, SiloTargets.Count);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [TestMethod]
    public void AnUnreadableSidecarIsKeptByTheNextSave()
    {
        var dir = Path.Combine(Path.GetTempPath(), "silotargets-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var save = Path.Combine(dir, "game.dsv");
            const string Newer = "multisun-silo-targets 2\n1 1 2\n";
            File.WriteAllText(save + ".msdyson", Newer);
            Check.IsFalse(SiloTargets.Load(save, out _));

            Check.AreEqual(save + ".msdyson.unreadable", SiloTargets.Save(save)); // no targets, but the file is not ours to remove
            Check.AreEqual(Newer, File.ReadAllText(save + ".msdyson.unreadable"));
            Check.IsFalse(File.Exists(save + ".msdyson"));

            File.WriteAllText(save + ".msdyson", Newer);
            Check.IsFalse(SiloTargets.Load(save, out _));
            SiloTargets.SetSilently(5, 5, 1);
            Check.AreEqual(save + ".msdyson.unreadable2", SiloTargets.Save(save));
            Check.AreEqual(Newer, File.ReadAllText(save + ".msdyson.unreadable2"));
            Check.IsTrue(SiloTargets.Load(save, out _));
            Check.AreEqual(1, SiloTargets.Get(5, 5));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
