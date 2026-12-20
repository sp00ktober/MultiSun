using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Lighting;

namespace MultiSun.Tests.Lighting;

[TestClass]
public class ModelLayerTests
{
    private static int LayerOf(params ShaderKind[] kinds) => ModelLayer.Of(kinds);

    [TestMethod]
    public void FixedModelsMoveToLayerThree()
    {
        Check.AreEqual(3, LayerOf(ShaderKind.Edited));
        Check.AreEqual(3, LayerOf(ShaderKind.Kept));
        Check.AreEqual(3, LayerOf(ShaderKind.Edited, ShaderKind.Kept, ShaderKind.Unlit));
    }

    [TestMethod]
    public void OneUnfixedMaterialKeepsTheModelOnLayerZero()
    {
        Check.AreEqual(0, LayerOf(ShaderKind.Edited, ShaderKind.Unfixed));
        Check.AreEqual(0, LayerOf(ShaderKind.Unfixed, ShaderKind.Kept));
    }

    // Nothing an extra light would draw: moving it gains nothing.
    [TestMethod]
    public void UnlitOrEmptyModelsStayOnLayerZero()
    {
        Check.AreEqual(0, LayerOf(ShaderKind.Unlit, ShaderKind.Unlit));
        Check.AreEqual(0, LayerOf());
    }

    // A lone Unfixed material and an unlit effect submesh stay on the game's layer; ours moves.
    [TestMethod]
    public void ADrawMovesByItsMaterialsKind()
    {
        Check.AreEqual(LightPlan.ExtraLayer, LayerOf(ShaderKind.Edited));
        Check.AreEqual(0, LayerOf(ShaderKind.Unlit));
        Check.AreEqual(0, LayerOf(ShaderKind.Unfixed));
    }
}
