using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MultiSun.Lighting;

// What a renderer of a model does: moves to layer 3, stays because of a collider or a rigid body on its GameObject (physics
// sees the layer), because no extra light draws its materials, or because the model has a material that is not fixed.
internal enum RendererFate { Move, Physics, Unlit, ModelStays }

// Where a model went: its layer and how many of its renderers moved, were mirrored, stayed with physics, stayed unlit.
internal readonly struct Placement
{
    public Placement(int layer, int moved, int mirrored, int physics, int unlit)
    {
        Layer = layer;
        Moved = moved;
        Mirrored = mirrored;
        Physics = physics;
        Unlit = unlit;
    }

    public int Layer { get; }
    public int Moved { get; }
    public int Mirrored { get; }
    public int Physics { get; }
    public int Unlit { get; }

    public override string ToString() => $"model on layer {Layer}, {Moved} renderers moved, {Mirrored} mirrored, {Physics} left with a collider, {Unlit} left unlit";
}

// Puts a model's renderers on layer 3 by ModelLayer's rule over all their materials.
internal static class RendererPlacement
{
    // The model's layer by ModelLayer's rule over all its renderers' materials, and each renderer's fate. Only a renderer with
    // an edited or kept material and no physics on its GameObject moves.
    internal static (int Layer, RendererFate[] Fates) Plan(IReadOnlyList<(IReadOnlyList<ShaderKind> Kinds, bool Physics)> renderers)
    {
        var layer = ModelLayer.Of(renderers.SelectMany(renderer => renderer.Kinds));
        var fates = renderers.Select(renderer =>
            layer == 0 ? RendererFate.ModelStays : ModelLayer.Of(renderer.Kinds) == 0 ? RendererFate.Unlit : renderer.Physics ? RendererFate.Physics : RendererFate.Move).ToArray();
        return (layer, fates);
    }

    // Puts a model's renderers on layer 3 as Plan says; a plain mesh renderer that physics holds on its layer is drawn again by
    // a child of its own on layer 3 and switched off (nothing in the game reads it). Returns the
    // model's layer and the counts moved, mirrored, left with physics, left unlit.
    internal static Placement Place(IEnumerable<Renderer> model)
    {
        var renderers = model.Where(renderer => renderer != null).ToArray();
        var (layer, fates) = Plan(renderers.Select(renderer => ((IReadOnlyList<ShaderKind>)Kinds(renderer).ToArray(), HasPhysics(renderer.gameObject))).ToArray());
        var mirrored = 0;
        for (var i = 0; i < renderers.Length; i++)
        {
            if (fates[i] == RendererFate.Move)
                renderers[i].gameObject.layer = layer;
            else if (fates[i] == RendererFate.Physics && Mirror(renderers[i], layer))
                mirrored++;
        }
        return new Placement(layer, fates.Count(fate => fate == RendererFate.Move), mirrored, fates.Count(fate => fate == RendererFate.Physics) - mirrored, fates.Count(fate => fate == RendererFate.Unlit));
    }

    private const string MirrorName = "MultiSun layer 3";

    private static bool Mirror(Renderer renderer, int layer)
    {
        if (renderer is not MeshRenderer original || original.GetComponent<MeshFilter>()?.sharedMesh is not { } mesh)
            return false;
        if (original.transform.Find(MirrorName) != null)
            return true;
        var gameObject = new GameObject(MirrorName) { layer = layer };
        gameObject.transform.SetParent(original.transform, false);
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var copy = gameObject.AddComponent<MeshRenderer>();
        copy.sharedMaterials = original.sharedMaterials;
        copy.shadowCastingMode = original.shadowCastingMode;
        copy.receiveShadows = original.receiveShadows;
        original.enabled = false;
        return true;
    }

    private static IEnumerable<ShaderKind> Kinds(Renderer renderer) =>
        renderer.sharedMaterials.Where(material => material != null && material.shader != null).Select(material => ShaderSwap.KindOf(material.shader));

    private static bool HasPhysics(GameObject gameObject) => gameObject.GetComponent<Collider>() != null || gameObject.GetComponent<Rigidbody>() != null;

    internal static void Log(string what, Placement placed) => Plugin.Log.LogInfo($"{what}: {placed}");
}
