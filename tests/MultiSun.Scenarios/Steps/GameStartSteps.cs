using System.Globalization;
using NebulaScenarios;
using NebulaScenarios.Contracts;
using NebulaScenarios.Steps;
using Reqnroll;

namespace MultiSun.Scenarios.Steps;

// TitanWorlds games: a profile from Fixtures/<name>.json, played single player (then saved and hosted by the steps of
// NebulaScenarios) or started in the lobby, and what the peers generated.
[Binding]
public class GameStartSteps(Cluster cluster, Game game, SessionSteps session)
{
    private static readonly TimeSpan LoadTimeout = TimeSpan.FromMinutes(6);

    private string _lobbyStart = "";

    [Given("^the host plays a new TitanWorlds game from the profile \"(.+)\" with (Dark Fog|Peace)$")]
    public async Task GivenHostPlaysNewGame(string profile, string mode) => await PlayNewGame(profile, mode, 0f);

    // The Dark Fog's hive density and occupancy raised, so that every star gets hives.
    [Given("^the host plays a new TitanWorlds game from the profile \"(.+)\" with (Dark Fog) of density (\\d+)$")]
    public async Task GivenHostPlaysNewGameWithDensity(string profile, string mode, int density) => await PlayNewGame(profile, mode, density);

    // The lobby's own path: a new multiplayer game, then the TitanWorlds panel's start instead of the lobby's.
    [Given("^the host starts a TitanWorlds game from the profile \"(.+)\" with (Dark Fog|Peace) in the multiplayer lobby$")]
    public async Task GivenHostStartsInLobby(string profile, string mode)
    {
        var host = (await session.Prepare(["host"]))[0];
        await host.Send(new HostNewGame { Seed = 1, StarCount = null, Port = cluster.Config.HostPort });
        await host.WaitFor(s => s is { Phase: Phase.Lobby, Role: Role.Host }, LoadTimeout, "host lobby");
        _lobbyStart = await host.Ask("lobby", Arguments(profile, mode, 0f));
        Console.WriteLine($"TitanWorlds lobby start: {_lobbyStart}");
        await host.WaitFor(s => s is { Phase: Phase.InGame, Role: Role.Host }, LoadTimeout, "hosted game");
        await host.Settle();
    }

    [Then("the lobby start of TitanWorlds succeeded")]
    public void ThenLobbyStartSucceeded() => Assert.AreEqual("started", _lobbyStart, "what the TitanWorlds lobby start reported");

    [When("every peer opens the starmap")]
    public async Task WhenEveryPeerOpensStarmap()
    {
        foreach (var peer in game.Peers)
        {
            await peer.Do(new SetStarmap { Open = true }, $"{peer.Name} opens the starmap");
        }
    }

    [When("every peer shuts the starmap")]
    public async Task WhenEveryPeerShutsStarmap()
    {
        foreach (var peer in game.Peers)
        {
            await peer.Do(new SetStarmap { Open = false }, $"{peer.Name} shuts the starmap");
        }
    }

    // TitanWorlds' own generation record, not Nebula's snapshot: it is what the contract and the checks of TitanWorlds saw.
    [Then("every peer generated the same TitanWorlds galaxy")]
    public async Task ThenSameGalaxy()
    {
        var records = await Task.WhenAll(game.Peers.Select(async peer => (peer.Name, Fields: Generation(await peer.Ask("generation")))));
        foreach (var (name, fields) in records)
        {
            Console.WriteLine($"{name} generated {string.Join(' ', fields)}");
            AssertTitanWorlds(name, fields);
        }
        foreach (var (name, fields) in records.Skip(1))
        {
            Assert.AreEqual(records[0].Fields[1], fields[1], $"snapshot hash of {name} against {records[0].Name}");
            Assert.AreEqual(records[0].Fields[2], fields[2], $"contract hash of {name} against {records[0].Name}");
        }
    }

    [Then("the host generated a TitanWorlds galaxy")]
    public async Task ThenHostGeneratedGalaxy() => AssertTitanWorlds("host", Generation(await game.Host.Ask("generation")));

    private async Task PlayNewGame(string profile, string mode, float density)
    {
        var host = (await session.Prepare(["host"]))[0];
        await host.Ask("start", Arguments(profile, mode, density));
        await host.WaitFor(s => s.Phase == Phase.InGame, LoadTimeout, "single player game");
        await host.Settle();
    }

    // "darkfog|peace DENSITY PROFILE", what the probe's start and lobby verbs take.
    private static string Arguments(string profile, string mode, float density) =>
        $"{(mode == "Peace" ? "peace" : "darkfog")} {density.ToString(CultureInfo.InvariantCulture)} {File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", profile + ".json"))}";

    // "context snapshotHash contractHash"
    private static string[] Generation(string record) => record.Length == 0 ? [] : record.Split(' ');

    private static void AssertTitanWorlds(string name, string[] fields)
    {
        Assert.HasCount(3, fields, $"{name} generated a galaxy");
        Assert.AreNotEqual("-", fields[2], $"{name} generated a TitanWorlds galaxy, not a vanilla one");
    }
}
