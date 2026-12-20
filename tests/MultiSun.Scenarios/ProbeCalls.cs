using NebulaScenarios;
using NebulaScenarios.Contracts;

namespace MultiSun.Scenarios;

// The one way the steps call MultiSun's probe (MultiSun.NebulaProbe.Probe.Run).
internal static class ProbeCalls
{
    private const string ProbeType = "MultiSun.NebulaProbe.Probe";

    internal static Task<string> Ask(this Instance peer, string verb, string args = "") =>
        peer.Send(new AskMod { Type = ProbeType, Verb = verb, Args = args });

    internal static async Task<int> SunCount(this Instance peer) => Report.Integer(await peer.Ask("suns"));
}
