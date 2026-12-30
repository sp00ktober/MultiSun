using NebulaScenarios;
using NebulaScenarios.Contracts;
using Reqnroll;

namespace MultiSun.Scenarios.Steps;

// Spheres, ejectors and silos on the host's planets, and launches from them.
[Binding]
public class LaunchSteps(Game game)
{
    // The id of the ejector or silo built last, which the steps that set a target name by its kind.
    private readonly Dictionary<string, int> _built = [];

    [Given("the host rigs a sphere with sails for every sun of the birth system")]
    public async Task GivenHostRigs() => Console.WriteLine($"rig: {await game.Host.Ask("rig")}");

    [Given("the host switches the test power on")]
    public async Task GivenPower() => Console.WriteLine(await game.Host.Ask("power"));

    [Given("the host designs the sphere of every sun of the birth system")]
    public async Task GivenSpheres()
    {
        for (var slot = 0; slot < await game.Host.SunCount(); slot++)
        {
            Console.WriteLine($"sphere {slot}: {await game.Host.Ask("design", $"{slot}")}");
        }
    }

    [Given("^the host builds an? (ejector|silo) (\\d+) m east, loaded$")]
    public async Task GivenHostBuilds(string kind, int east) => await Build(kind, east);

    // An ejector and a silo per sun, side by side on the planet the host is on, each set to that sun.
    [Given("the host builds a loaded ejector and silo for every sun")]
    public async Task GivenLaunchers()
    {
        var planet = (await game.Host.Send(new GetStatus())).LocalPlanetId;
        for (var slot = 0; slot < await game.Host.SunCount(); slot++)
        {
            var ejector = await Build("ejector", 10 * slot + 6);
            var silo = await Build("silo", 10 * slot + 12);
            Console.WriteLine(await game.Host.Ask("ejector", $"{ejector} {slot} 1"));
            Console.WriteLine(await game.Host.Ask("silo", $"{planet} {silo} {slot}"));
        }
    }

    // Through each peer's own window or button: the ejector's orbit button, the silo's sun setting.
    [Given("^(the host|client A) sets the (ejector|silo) to sun (\\d+) orbit (\\d+)$")]
    [When("^(the host|client A) sets the (ejector|silo) to sun (\\d+) orbit (\\d+)$")]
    public async Task SetsTarget(string who, string kind, int sun, int orbit)
    {
        var peer = game.Peer(who.Replace("the ", ""));
        var planet = (await peer.Send(new GetStatus())).LocalPlanetId;
        var id = _built.GetValueOrDefault(kind, 1);
        Console.WriteLine(kind == "ejector"
            ? await peer.Ask("ejector", $"{id} {sun} {orbit}")
            : await peer.Ask("silo", $"{planet} {id} {sun}"));
    }

    [When("^(host|client A) launches (\\d+) sails from another planet to sun (\\d+) orbit (\\d+)$")]
    public async Task WhenLaunches(string who, int count, int sun, int orbit) =>
        Console.WriteLine(await game.Peer(who).Ask("launch", $"{sun} {orbit} {count}"));

    [Given("^the host keeps launching sails from another planet to sun (\\d+) orbit (\\d+)$")]
    public async Task GivenStream(int sun, int orbit) => Console.WriteLine(await game.Host.Ask("stream", $"{sun} {orbit}"));

    [When("the host stops launching sails")]
    public async Task WhenStreamStops() => Console.WriteLine(await game.Host.Ask("stream"));

    [When("^host launches (\\d+) sails to an ordinary star's sphere$")]
    public async Task WhenPlain(int count) => Console.WriteLine(await game.Host.Ask("plain", $"{count}"));

    private async Task<int> Build(string kind, int east)
    {
        var id = Report.Integer(await game.Host.Ask("build", $"{kind} {east}"));
        Assert.AreNotEqual(0, id, $"the {kind} was built");
        _built[kind] = id;
        return id;
    }
}
