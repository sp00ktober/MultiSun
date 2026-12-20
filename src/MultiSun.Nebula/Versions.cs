namespace MultiSun.Nebula;

// What host and clients must share: the core's version and this sync's revision (raise Protocol when a packet or a rule changes).
internal static class Versions
{
    public const int Protocol = 1;

    public static string Compose(string core) => $"{core}+{Protocol}";

    // Same core, same revision: the sync has no compatible-but-different state.
    public static bool Same(string host, string client) => host == client;
}
