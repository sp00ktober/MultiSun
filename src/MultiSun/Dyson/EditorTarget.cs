using MultiSun.Suns;

namespace MultiSun.Dyson;

// The sun the Dyson editor opens on when an ejector or silo window opened it, instead of the system's primary sun.
internal static class EditorTarget
{
    private static StarData _pending;

    public static void Set(StarData sun) => _pending = sun;

    // The pending sun when it belongs to the system, once.
    public static StarData Take(SunSystem system)
    {
        var sun = _pending;
        _pending = null;
        return sun != null && system.IndexOf(sun) >= 0 ? sun : null;
    }
}
