using System.Globalization;

namespace MultiSun.Scenarios;

// One peer's text of the probe's "report" (SystemReport in MultiSun.NebulaProbe): lines of `name value ... key=value`.
public sealed class Report(string text)
{
    // What the peers share of a sun line: the word sun, its star index and these fields. Rockets, bullets, sails and positions
    // in flight differ by
    // when a peer looks, and have their own checks.
    private static readonly string[] SharedFields = ["sun", "sphere=", "orbits=", "radii=", "layers=", "hives="];

    private static readonly string[] SharedLines = ["system", "host", "silo", "at "];

    // A bullet in flight is drawn within this share of its orbit's radius: the game scatters each launch (measured about 2 to 4
    // percent), so 12 percent fails only a wrong star or planet.
    public const double BulletEndTolerance = 0.12;

    public string Text => text;

    public IReadOnlyList<string> Lines { get; } = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);

    public IReadOnlyList<string> SunLines => [.. Lines.Where(line => line.StartsWith("sun ", StringComparison.Ordinal))];

    // The index of the star that is the sun at slot.
    public string StarIndex(int slot) => SunLines[slot].Split(' ')[1];

    public bool HasLineStarting(string prefix) => Lines.Any(line => line.StartsWith(prefix, StringComparison.Ordinal));

    // The system, host, silo and position lines as they are, the sun lines reduced to what the peers share.
    public IReadOnlyList<string> Stable() =>
    [
        .. Lines.Where(line => SharedLines.Any(prefix => line.StartsWith(prefix, StringComparison.Ordinal))),
        .. SunLines.Select(line => string.Join(' ', line.Split(' ').Where(word => SharedFields.Any(field => word.StartsWith(field, StringComparison.Ordinal)) || int.TryParse(word, out _))))
    ];

    // The progress, the distance of the end from the star and the launch tick of each sail in flight to the star, from its
    // "detail" line.
    public IReadOnlyList<(double Progress, double End, int Launched)> Sails(string starIndex) =>
    [
        .. Lines.Select(line => line.Split(' ')).First(words => words[0] == "detail" && words[1] == starIndex).Skip(2).Where(word => word.Contains(':'))
            .Select(word => word.Split(':')).Select(part => (Number(part[0]), Number(part[1]), Integer(part[2])))
    ];

    // The host's tick of the star's sphere that this client received.
    public int ExportTick(string starIndex) => Integer(Lines.Select(line => line.Split(' ')).First(words => words[0] == "export" && words[1] == starIndex)[2]);

    // The value of `name=` in a line.
    public static string Field(string line, string name) =>
        line.Split(' ').FirstOrDefault(word => word.StartsWith(name + "=", StringComparison.Ordinal))?[(name.Length + 1)..]
        ?? throw new FormatException($"no {name}= in \"{line}\"");

    public static int Integer(string text) => int.Parse(text, CultureInfo.InvariantCulture);

    public static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    // The closest and the furthest end of the bullets in flight ("bullets=3[10.5..20]"); none for "bullets=0".
    public static IReadOnlyList<double> BulletEnds(string line)
    {
        var bullets = Field(line, "bullets");
        return bullets == "0" ? [] : [.. bullets[(bullets.IndexOf('[') + 1)..].TrimEnd(']').Split("..").Select(Number)];
    }

    public static IReadOnlyList<double> Radii(string line) => [.. Field(line, "radii").Split(',').Select(Number)];

    // How far the bullet ends lie from the nearest orbit, as a share of its radius, at worst.
    public static double WorstEndError(string line)
    {
        var radii = Radii(line);
        return BulletEnds(line).Max(end => radii.Min(radius => Math.Abs(radius - end) / radius));
    }

    // The ejector lines of the report, which a client holds only for the planets it loaded.
    public IReadOnlyList<string> EjectorLines => [.. Lines.Where(line => line.StartsWith("ejector", StringComparison.Ordinal))];

    // The shape lines (SystemReport.Shape) without what depends on when a peer looks: built nodes, cells and sails.
    public static IReadOnlyList<string> StableShape(string shapeText) =>
    [
        .. shapeText.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => string.Join(' ', line.Split(' ').Where(word => !word.StartsWith("built=", StringComparison.Ordinal)
                                                                           && !word.StartsWith("cells=", StringComparison.Ordinal)
                                                                           && !word.StartsWith("sails=", StringComparison.Ordinal))))
    ];
}
