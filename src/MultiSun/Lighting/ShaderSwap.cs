using System;
using System.Collections.Generic;
using System.Linq;
using MultiSun.Edits;
using ShaderLoader;
using UnityEngine;

namespace MultiSun.Lighting;

// How a material's shader treats an extra sun's light (ShaderSwap.KindOf).
internal enum ShaderKind
{
    Edited, // ours, after the guard passed
    Kept,     // a Kept row's game shader, after the guard passed
    Unlit,    // no ForwardAdd pass: no extra light draws it
    Unfixed,  // a ForwardAdd pass that would draw an extra light wrong
}

// Which game shaders have an edited one (ShaderLoader builds it from our edit sets: Shaders.Built) and which are kept. A
// shader the loader could not build stays the game's. A Kept shader stays too and counts as fixed if its identity is the
// pinned one (KeptShaders, ShaderIdentity).
internal static class ShaderSwap
{
    private static readonly Dictionary<Shader, Shader> Decided = new();           // game shader -> edited, or null
    private static readonly Dictionary<Shader, Shader> OriginalByEdited = new();        // edited (or a stranger's) -> game shader
    private static readonly HashSet<Shader> Kept = new();                         // kept game shaders that passed
    private static readonly Dictionary<Shader, bool> ForwardAdd = new();          // HasForwardAdd's answers
    private static readonly HashSet<string> Owned = new();                         // game shaders our accepted sets edit

    // Whether every shader of the terrain and the gas giants has an edited one; false until the loader is done.
    public static bool TerrainActive { get; private set; }

    public static void Register()
    {
        foreach (var set in EditSets.All)
        {
            try
            {
                if (Shaders.Add(set)) // false: another mod edits one of its shaders, ShaderLoader logs which
                    Owned.UnionWith(set.Shaders);
            }
            catch (Exception exception)
            {
                Plugin.Log.LogError($"Edit set {set.Id}: {exception.Message}");
            }
        }
        Shaders.Ready += () => TerrainActive = EditSets.Terrain.All(name => BuiltOurs(name) != null);
    }

    // Our edited shader: never another mod's, which lacks the suns' inputs.
    private static Shader BuiltOurs(string name) => Owned.Contains(name) ? Shaders.Built(name) : null;

    // The edited shader for a game shader, or null when there is none.
    public static Shader Replacement(Shader game) => game != null ? Decide(game) : null;

    // The game shader that an edited one replaces, or null if shader is not one of ours.
    public static Shader Original(Shader edited) => edited != null && OriginalByEdited.TryGetValue(edited, out var game) ? game : null;

    // A shader from elsewhere that stands for a game shader: KindOf says Edited and Original answers the game shader.
    internal static void RegisterStandIn(Shader standIn, Shader game)
    {
        OriginalByEdited[standIn] = game;
        Decided[standIn] = null;
    }

    // How a shader treats an extra sun's light, for ModelLayer: edited, a kept game shader that passed the guard, one that
    // no extra light draws, or one that would draw it wrong.
    public static ShaderKind KindOf(Shader shader)
    {
        if (shader == null)
            return ShaderKind.Unfixed;
        if (OriginalByEdited.ContainsKey(shader))
            return ShaderKind.Edited;
        Decide(shader);
        if (Kept.Contains(shader))
            return ShaderKind.Kept;
        if (!ForwardAdd.TryGetValue(shader, out var hasForwardAdd))
            ForwardAdd[shader] = hasForwardAdd = ShaderIdentity.HasForwardAdd(shader);
        return hasForwardAdd ? ShaderKind.Unfixed : ShaderKind.Unlit;
    }

    // Puts the edited shader on the material if it uses a game shader that has one; returns whether it did.
    public static bool Apply(Material material)
    {
        if (material == null)
            return false;
        var edited = Replacement(material.shader);
        if (edited == null)
            return false;
        material.shader = edited;
        return true;
    }

    // Apply for each material of a sequence; null-safe, as are its items.
    public static void Apply(IEnumerable<Material> materials)
    {
        foreach (var material in materials ?? Enumerable.Empty<Material>())
            Apply(material);
    }

    private static Shader Decide(Shader game)
    {
        if (Decided.TryGetValue(game, out var known))
            return known;
        Shader edited = null;
        var built = BuiltOurs(game.name);
        if (built != null && built != game) // built == game: the edited shader itself
        {
            edited = built;
            OriginalByEdited[edited] = game;
        }
        else if (KeptShaders.Has(game.name))
        {
            var identity = ShaderIdentity.Of(game);
            if (KeptShaders.Matches(game.name, identity))
            {
                Kept.Add(game);
                Plugin.Log.LogInfo($"'{game.name}' kept (identity {identity})");
            }
            else
            {
                Plugin.Log.LogWarning($"'{game.name}': identity {identity} is not the pinned one; keeping the game's, models with it stay on layer 0");
            }
        }
        Decided[game] = edited;
        return edited;
    }
}
