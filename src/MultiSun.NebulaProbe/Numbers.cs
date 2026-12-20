using System.Globalization;

namespace MultiSun.NebulaProbe;

// Numbers in report lines and arguments, the same on every machine.
internal static class Numbers
{
    internal static string OneDecimal(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    internal static string TwoDecimals(double value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    internal static int ParseInt(string text) => int.Parse(text, CultureInfo.InvariantCulture);

    internal static float ParseFloat(string text) => float.Parse(text, CultureInfo.InvariantCulture);
}
