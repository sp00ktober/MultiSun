using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Lighting;

namespace MultiSun.Tests.Lighting;

[TestClass]
public class RendererPlacementTests
{
    private static (IReadOnlyList<ShaderKind>, bool) Renderer(bool physics, params ShaderKind[] kinds) => (kinds, physics);

    private static (int Layer, RendererFate[] Fates) Plan(params (IReadOnlyList<ShaderKind>, bool)[] renderers) => RendererPlacement.Plan(renderers);

    [TestMethod]
    public void ReplacedAndKeptRenderersMoveWithoutPhysics()
    {
        var plan = Plan(Renderer(false, ShaderKind.Edited), Renderer(false, ShaderKind.Kept), Renderer(false, ShaderKind.Edited, ShaderKind.Unlit));
        Check.AreEqual(3, plan.Layer);
        CollectionAssert.AreEqual(new[] { RendererFate.Move, RendererFate.Move, RendererFate.Move }, plan.Fates);
    }

    // The player prefab's boxes are renderers with a collider on the same GameObject: layer 3 would change what they hit.
    [TestMethod]
    public void ARendererWithPhysicsStaysWhereItIs()
    {
        var plan = Plan(Renderer(false, ShaderKind.Edited), Renderer(true, ShaderKind.Kept));
        Check.AreEqual(3, plan.Layer);
        CollectionAssert.AreEqual(new[] { RendererFate.Move, RendererFate.Physics }, plan.Fates);
    }

    [TestMethod]
    public void ParticlesNoExtraLightDrawsStayOnTheirLayer()
    {
        var plan = Plan(Renderer(false, ShaderKind.Edited), Renderer(false, ShaderKind.Unlit), Renderer(false));
        CollectionAssert.AreEqual(new[] { RendererFate.Move, RendererFate.Unlit, RendererFate.Unlit }, plan.Fates);
    }

    // As for the buildings: one material the extra light would draw wrong keeps the whole model on the game's layer.
    [TestMethod]
    public void OneUnfixedMaterialKeepsTheWholeModel()
    {
        var plan = Plan(Renderer(false, ShaderKind.Edited), Renderer(false, ShaderKind.Unfixed));
        Check.AreEqual(0, plan.Layer);
        Check.IsTrue(plan.Fates.All(f => f == RendererFate.ModelStays));
    }

    [TestMethod]
    public void AModelOfNothingLitStays()
    {
        Check.AreEqual(0, Plan(Renderer(false, ShaderKind.Unlit), Renderer(false)).Layer);
    }
}
