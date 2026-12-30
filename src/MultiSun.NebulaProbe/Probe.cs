using System;
using System.Globalization;
using System.Linq;
using MultiSun.Nebula;
using static MultiSun.NebulaProbe.Numbers;

namespace MultiSun.NebulaProbe;

// What the scenario runner asks of a peer, as `AskMod` with this class's name: a report of the suns, spheres, hives, silo targets
// and ejector orbits, and the few actions the scenarios take on them. Inert unless called.
public static class Probe
{
    // The verbs and their arguments (the text after the verb, separated by spaces):
    //   report | shape | suns | held | rig | power
    //   launch SLOT ORBIT COUNT | stream SLOT ORBIT | stream | plain COUNT | design SLOT
    //   silo PLANET SILO SLOT | ejector EJECTOR SLOT ORBIT | build ejector|silo EAST
    //   start darkfog|peace DENSITY PROFILE | lobby darkfog|peace DENSITY PROFILE | generation
    public static string Run(string verb, string args)
    {
        CleanFrames.Quiet = true;
        args ??= "";
        var words = args.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        try
        {
            return verb switch
            {
                "report" => SystemReport.Report(),
                "shape" => SystemReport.Shape(),
                "suns" => BirthSystem.Get().Suns.Count.ToString(CultureInfo.InvariantCulture),
                "held" => BirthSystem.Get().Suns.Count(sun => SphereLoading.Holds(sun.index)).ToString(CultureInfo.InvariantCulture),
                "rig" => SailBullets.Rig(),
                "launch" => SailBullets.Launch(ParseInt(words[0]), ParseInt(words[1]), ParseInt(words[2])),
                "stream" => words.Length == 0 ? SailStream.Stop() : SailStream.Start(ParseInt(words[0]), ParseInt(words[1])),
                "plain" => SailBullets.LaunchPlain(ParseInt(words[0])),
                "design" => SphereDesigner.Design(ParseInt(words[0])),
                "power" => Launchers.Power(),
                "silo" => Launchers.Silo(ParseInt(words[0]), ParseInt(words[1]), ParseInt(words[2])),
                "ejector" => Launchers.Ejector(ParseInt(words[0]), ParseInt(words[1]), ParseInt(words[2])),
                "build" => Launchers.Build(words[0], ParseFloat(words[1])),
                "start" => TitanWorldsGame.Start(args),
                "lobby" => TitanWorldsGame.StartInLobby(args),
                "generation" => TitanWorldsGame.LastGeneration(),
                _ => throw new ArgumentException($"unknown verb {verb}")
            };
        }
        catch (Exception e)
        {
            // The runner only sees where the reflection call rethrows; the failing verb carries its own stack.
            throw new InvalidOperationException($"probe verb {verb} failed: {e}", e);
        }
    }
}
