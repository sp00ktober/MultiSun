using System;
using System.Collections;
using System.Linq;
using System.Reflection;

namespace MultiSun.NebulaProbe;

// Starts games the way TitanWorlds' new-game panel does, and reads what it generated. TitanWorlds' setup types are internal, so
// this goes through reflection: a TitanWorlds that changed them fails here with the name that is missing.
internal static class TitanWorldsGame
{
    private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

    private static readonly Assembly Mod = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == "TitanWorlds")
                                           ?? throw new InvalidOperationException("TitanWorlds is not loaded");

    private static Type Hooks => TypeOf("GameIntegration.GalaxySetupHooks");

    // Arguments: darkfog|peace, the Dark Fog's hive density (0: the game's own), and the profile's JSON (the rest of the text).
    // From the main menu: previews the profile and starts it with its selection, as the panel's start and goal screen do.
    internal static string Start(string arguments)
    {
        var (darkFog, density, profile) = Split(arguments);
        var (frozen, original) = Settings(profile, darkFog, density);
        var setup = Activator.CreateInstance(Nested("Setup"));
        var descriptor = Preview(frozen, original, setup);
        var selections = Field(Hooks, null, "Selections");
        Method(selections.GetType(), "Add").Invoke(selections, new[] { descriptor, Selection(frozen) });
        DSPGame.StartGameSkipPrologue(descriptor);
        return "starting";
    }

    // In the lobby: the open panel's own setup previews, then its own start runs. Returns "started" or what went wrong.
    internal static string StartInLobby(string arguments)
    {
        var (darkFog, _, profile) = Split(arguments);
        var owner = UIRoot.instance.galaxySelect;
        var panels = (IDictionary)Field(Hooks, null, "Panels");
        if (!panels.Contains(owner))
        {
            return "the lobby has no TitanWorlds panel";
        }
        var setup = panels[owner];
        var (frozen, _) = Settings(profile, darkFog, 0f);
        var original = (GameDesc)Method(Hooks, "ReadDescriptor").Invoke(null, new object[] { owner });
        original.isPeaceMode = !darkFog;
        Preview(frozen, original, setup);
        try
        {
            Method(Hooks, "Start").Invoke(null, new[] { owner, setup, frozen });
        }
        catch (TargetInvocationException e)
        {
            return $"failed: {e.InnerException?.GetType().Name}: {e.InnerException?.Message}";
        }
        return "started";
    }

    // "context snapshotHash contractHash" of the last galaxy TitanWorlds generated on this peer, "-" for the contract of a
    // vanilla one; empty before the first.
    internal static string LastGeneration()
    {
        var plugin = TypeOf("Plugin.TitanWorldsPlugin");
        object Get(string name) => plugin.GetProperty(name)?.GetValue(null);
        return Get("LastSnapshotHash") == null ? "" : $"{Get("LastContext")} {Get("LastSnapshotHash")} {Get("LastContractSha256") ?? "-"}";
    }

    private static (bool DarkFog, float Density, string Profile) Split(string arguments)
    {
        var parts = arguments.Split(new[] { ' ' }, 3);
        return (parts[0] == "darkfog", Numbers.ParseFloat(parts[1]), parts[2]);
    }

    // The profile's settings, frozen, and the descriptor a new game starts from.
    private static (object Frozen, GameDesc Original) Settings(string profile, bool darkFog, float hiveDensity)
    {
        var settings = Method(TypeOf("Configuration.UserProfileJson"), "Parse").Invoke(null, new object[] { profile });
        var seed = (int)Field(settings.GetType(), settings, "Seed");
        var starCount = (int)Field(settings.GetType(), settings, "StarCount");
        var original = new GameDesc();
        original.SetForNewGame(UniverseGen.algoVersion, seed, starCount, 1, 1f);
        original.isPeaceMode = !darkFog;
        if (hiveDensity > 0f)
        {
            var combat = original.combatSettings;
            combat.maxDensity = hiveDensity;
            combat.initialColonize = hiveDensity;
            original.combatSettings = combat;
        }
        return (Method(settings.GetType(), "Freeze").Invoke(settings, null), original);
    }

    // The panel's preview of the frozen settings, which records them and the preview's fingerprint in setup; the descriptor to
    // start with is then setup.PreviewDescriptor.
    private static GameDesc Preview(object frozen, GameDesc original, object setup)
    {
        Func<GameDesc, GalaxyData> create = UniverseGen.CreateGalaxy;
        Method(Hooks, "GeneratePreview").Invoke(null, new[] { original, frozen, setup, null, create });
        // TitanWorlds exports and starts only the preview its open panel would start; the probe has no open panel, so it answers.
        var panelStart = setup.GetType().GetField("PanelStart", Any);
        panelStart?.SetValue(setup, Method(typeof(TitanWorldsGame), nameof(Returning))
            .MakeGenericMethod(panelStart.FieldType.GetGenericArguments()[0]).Invoke(null, new[] { frozen }));
        return (GameDesc)Field(setup.GetType(), setup, "PreviewDescriptor");
    }

    // new Selection(frozen), its optional parameters at their defaults.
    private static object Selection(object frozen)
    {
        var constructor = Nested("Selection").GetConstructors(Any).Single(candidate => !candidate.IsStatic);
        return constructor.Invoke(constructor.GetParameters().Select((parameter, index) => index == 0 ? frozen : parameter.DefaultValue).ToArray());
    }

    private static Func<T> Returning<T>(T value) => () => value;

    private static Type TypeOf(string name) => Mod.GetType("TitanWorlds." + name) ?? throw new InvalidOperationException($"TitanWorlds has no type {name}");

    private static Type Nested(string name) => Hooks.GetNestedType(name, Any) ?? throw new InvalidOperationException($"TitanWorlds has no type {name} in its setup hooks");

    private static MethodInfo Method(Type type, string name) => type.GetMethod(name, Any) ?? throw new InvalidOperationException($"{type.Name} has no method {name}");

    private static object Field(Type type, object instance, string name) =>
        (type.GetField(name, Any) ?? throw new InvalidOperationException($"{type.Name} has no field {name}")).GetValue(instance);
}
