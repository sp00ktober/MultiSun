using System.Diagnostics;
using NebulaScenarios;
using Reqnroll;

namespace MultiSun.Scenarios.Steps;

// What each peer reports of its suns, and what the peers' reports must agree on.
[Binding]
public class ReportSteps(Game game)
{
    // The time a peer's last packets get to arrive before a check reads its report again.
    private static readonly TimeSpan ArriveDelay = TimeSpan.FromMilliseconds(1500);

    // A sail this far on its way at a check just after the join was in flight at the join.
    private const double InFlightAtJoin = 0.2;
    private const double Arriving = 0.98; // the host reports a moment later: its copy may have arrived and gone

    private static readonly TimeSpan SailTimeout = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan SphereTimeout = TimeSpan.FromMinutes(3);

    private readonly Dictionary<(string Name, string Peer), Report> _reports = [];

    // Prints each peer's report and keeps it for the checks.
    [When("^every peer reports its suns as \"(.+)\"$")]
    public async Task WhenReports(string name)
    {
        foreach (var peer in game.Peers)
        {
            var report = await TakeReport(name, peer);
            Console.WriteLine($"--- {peer.Name} {name}\n{report.Text}");
        }
    }

    [Then("^the report \"(.+)\" of (host|client A) has a line starting \"(.+)\"$")]
    public async Task ThenLine(string name, string who, string prefix)
    {
        var report = await Refresh(name, who);
        Assert.IsTrue(report.HasLineStarting(prefix), $"{who} has no line starting \"{prefix}\":\n{report.Text}");
    }

    [Then("^the report \"(.+)\" of (host|client A) has no line starting \"(.+)\"$")]
    public async Task ThenNoLine(string name, string who, string prefix)
    {
        var report = await Refresh(name, who);
        Assert.IsFalse(report.HasLineStarting(prefix), $"{who} has a line starting \"{prefix}\":\n{report.Text}");
    }

    [Then("^every peer's report \"(.+)\" has (\\d+) suns with a sphere each and hives on some$")]
    public void ThenSpheres(string name, int suns)
    {
        foreach (var peer in game.Peers)
        {
            var report = _reports[(name, peer.Name)];
            Assert.HasCount(suns, report.SunLines, $"{peer.Name} suns");
            foreach (var line in report.SunLines)
            {
                StringAssert.Contains(line, "sphere=yes", $"{peer.Name}: {line}");
            }
            Assert.IsTrue(report.SunLines.Any(line => !line.Contains("hives=0")), $"{peer.Name}: no sun has hives");
            StringAssert.Contains(report.Text, "sphere=no hives=0", $"{peer.Name}: the host has no sphere and no hives");
        }
    }

    [Then("^every peer's report \"(.+)\" has hives at every sun$")]
    public void ThenHives(string name)
    {
        foreach (var peer in game.Peers)
        {
            foreach (var line in _reports[(name, peer.Name)].SunLines)
            {
                Assert.IsFalse(line.Contains("hives=0"), $"{peer.Name}: {line}");
            }
        }
    }

    // The lines that must be the same on every peer: spheres, orbits, hives, silo targets, ejector orbits.
    [Then("^the peers' reports \"(.+)\" agree on spheres, hives, silos and ejectors$")]
    public void ThenAgree(string name)
    {
        var stable = game.Peers.Select(peer => (peer.Name, Lines: _reports[(name, peer.Name)].Stable())).ToList();
        foreach (var (peer, lines) in stable.Skip(1))
        {
            CollectionAssert.AreEqual(stable[0].Lines.ToList(), lines.ToList(), $"{peer} against {stable[0].Name}");
        }
        Assert.IsTrue(stable[0].Lines.Any(line => line.StartsWith("sun ", StringComparison.Ordinal)), "the report has suns");
        // A client holds only the planets it loaded; what it holds, the host holds alike.
        var hostEjectors = _reports[(name, game.Host.Name)].EjectorLines.ToList();
        foreach (var peer in game.Peers.Skip(1))
        {
            foreach (var line in _reports[(name, peer.Name)].EjectorLines)
            {
                CollectionAssert.Contains(hostEjectors, line, $"{peer.Name} ejector line");
            }
        }
    }

    // Sun positions come from the tick alone: each peer's suns sit where the kinematics put them at its tick.
    [Then("^every peer's report \"(.+)\" has its suns within (\\d+) units of the kinematics at its tick$")]
    public void ThenDrift(string name, int units)
    {
        foreach (var peer in game.Peers)
        {
            var drifts = _reports[(name, peer.Name)].SunLines.Select(line => Report.Number(Report.Field(line, "drift"))).ToList();
            Assert.IsNotEmpty(drifts);
            foreach (var drift in drifts)
            {
                Assert.IsLessThan(units, drift, $"{peer.Name} sun drift");
            }
        }
    }

    [Then("^the report \"(.+)\" of (host|client A) shows rockets in flight to sun (\\d+)$")]
    public void ThenRockets(string name, string who, int slot)
    {
        var line = Of(name, who).SunLines[slot];
        Assert.IsGreaterThan(0, Report.Integer(Report.Field(line, "rockets")), $"{who}: {line}");
    }

    // In-flight sail bullets of the sun at slot on the peer: their end points lie on its orbit, around the sun, and every one is
    // drawn where it ends (left at the world origin its arrival flash fills the screen of a mecha in space).
    [Then("^the report \"(.+)\" of (host|client A) shows sail bullets in flight to sun (\\d+) ending on its orbit$")]
    public void ThenBullets(string name, string who, int slot)
    {
        var line = Of(name, who).SunLines[slot];
        CheckEnds(line, who);
        Assert.Contains(" undrawn=0 ", line, $"{who} draws bullets elsewhere: {line}");
    }

    [Then("^the ordinary star's sail bullets in the report \"(.+)\" of (host|client A) end on its orbit$")]
    public void ThenPlain(string name, string who) =>
        CheckEnds(Of(name, who).Lines.First(line => line.StartsWith("plain ", StringComparison.Ordinal)), $"{who} ordinary star");

    // Waits by the sails and not by the clock: how far the host's game gets in a minute depends on the machine.
    [Given("^the host's sails to sun (\\d+) are well on their way$")]
    public async Task GivenSailsUnderWay(int slot)
    {
        for (var clock = Stopwatch.StartNew(); clock.Elapsed < SailTimeout; await Task.Delay(ArriveDelay))
        {
            var report = new Report(await game.Host.Ask("report"));
            if (report.Sails(report.StarIndex(slot)).Any(sail => sail.Progress >= InFlightAtJoin))
            {
                return;
            }
        }
        Assert.Fail($"no sail of the host got far on its way to sun {slot} in {SailTimeout}");
    }

    // A client is in the game before the host's last spheres have arrived; how long they take depends on the machine.
    [When("^client A holds the host's sphere of every sun$")]
    public async Task WhenClientHoldsSpheres()
    {
        var client = game.Peer("client A");
        var suns = await client.SunCount();
        var held = -1;
        for (var clock = Stopwatch.StartNew(); clock.Elapsed < SphereTimeout; await Task.Delay(ArriveDelay))
        {
            held = Report.Integer(await client.Ask("held"));
            if (held == suns)
            {
                Console.WriteLine($"client A held all {suns} spheres after {clock.Elapsed.TotalSeconds:F0} s");
                return;
            }
        }
        Assert.Fail($"client A holds {held} of {suns} spheres after {SphereTimeout}");
    }

    // Sails the client took over at the join end where the host's do. Later ones do not: each peer scatters its launches itself
    // (the game's random jitter).
    [Then("^client A's sails to sun (\\d+) that were in flight at the join end within (\\d+) units of the host's in the report \"(.+)\"$")]
    public void ThenEndsMatch(int slot, int units, string name)
    {
        var star = Of(name, "host").StarIndex(slot);
        var host = Of(name, "host").Sails(star);
        var client = Of(name, "client A").Sails(star).Where(sail => sail.Progress >= InFlightAtJoin && sail.Progress < Arriving).ToList();
        Assert.IsNotEmpty(client, $"client A has no sails to sun {slot} from before the join");
        Assert.IsNotEmpty(host, $"host has no sails to sun {slot}");
        var worst = client.Max(sail => host.Min(other => Math.Abs(other.End - sail.End)));
        Console.WriteLine($"{client.Count} of client A's sails against {host.Count} of the host's: worst {worst:F1} units");
        Assert.IsLessThan(units, worst, $"client A {string.Join(' ', client)}, host {string.Join(' ', host)}");
    }

    // Every peer's spheres hold the same nodes, frames and shells; what a peer has built by when it looks may differ.
    [Then("every peer's spheres have the same shape")]
    public async Task ThenShape()
    {
        var shapes = new List<(string Peer, IReadOnlyList<string> Lines)>();
        foreach (var peer in game.Peers)
        {
            var text = await peer.Ask("shape");
            Console.WriteLine($"{peer.Name}\n{text}");
            shapes.Add((peer.Name, Report.StableShape(text)));
        }
        foreach (var (peer, lines) in shapes.Skip(1))
        {
            CollectionAssert.AreEqual(shapes[0].Lines.ToList(), lines.ToList(), $"{peer} against {shapes[0].Peer}");
        }
        Assert.IsTrue(shapes[0].Lines.All(line => !line.Contains("nodes=0")), "every sun has nodes");
    }

    private Report Of(string name, string who) => _reports[(name, game.Peer(who).Name)];

    private async Task<Report> TakeReport(string name, Instance peer) => _reports[(name, peer.Name)] = new Report(await peer.Ask("report"));

    // The report again after a short wait, so that a check sees the state after the last step.
    private async Task<Report> Refresh(string name, string who)
    {
        await Task.Delay(ArriveDelay);
        foreach (var peer in game.Peers)
        {
            await TakeReport(name, peer);
        }
        return Of(name, who);
    }

    private static void CheckEnds(string line, string who)
    {
        Assert.IsNotEmpty(Report.BulletEnds(line), $"{who} has bullets in flight: {line}");
        var worst = Report.WorstEndError(line);
        Console.WriteLine($"{who}: bullet ends {line} worst {worst:P1}");
        Assert.IsLessThan(Report.BulletEndTolerance, worst, $"{who}: {line}");
    }
}
