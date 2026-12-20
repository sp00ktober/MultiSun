using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Lighting;
using UnityEngine;

namespace MultiSun.Tests.Lighting;

[TestClass]
public class LightPlanTests
{
    private const int Layer0 = 1, Layer3 = 1 << 3, Layer9 = 1 << 9;

    [TestMethod]
    public void MainMaskAndCameraGainLayerThreeOnly()
    {
        Check.AreEqual(Layer0 | Layer9 | Layer3, LightPlan.WithExtraLayer(Layer0 | Layer9));
        Check.AreEqual(Layer3, LightPlan.WithExtraLayer(Layer3));
    }

    [TestMethod]
    public void ExtraSunsLightLayerNineOnlyOnceTheTerrainIsReplaced()
    {
        Check.AreEqual(Layer3, LightPlan.ExtraMask(false));
        Check.AreEqual(Layer3 | Layer9, LightPlan.ExtraMask(true));
    }

    [TestMethod]
    public void NoExtraSunLightsLayerZero()
    {
        Check.AreEqual(0, LightPlan.ExtraMask(true) & Layer0);
    }

    [TestMethod]
    public void ExtraLightIsLitForAWeightAboveZero()
    {
        Check.IsTrue(LightPlan.IsLit(0.3f));
        Check.IsFalse(LightPlan.IsLit(0f));
    }

    [TestMethod]
    public void IntensityScalesWithTheWeight()
    {
        Check.AreEqual(0.6f, LightPlan.ExtraIntensity(2f, 0.3f), 1e-6);
    }

    [TestMethod]
    public void PixelLightsNeverShrink()
    {
        Check.AreEqual(4, LightPlan.PixelLightCount(2, 4));
        Check.AreEqual(8, LightPlan.PixelLightCount(8, 4));
    }

    [TestMethod]
    public void ShadowsFollowTheConfigAndTheGamesMode()
    {
        Check.AreEqual(LightShadows.None, LightPlan.Shadows(false, 0, true, 200, 205, 1).Shadows);
        Check.AreEqual(LightShadows.Soft, LightPlan.Shadows(true, 0, false, 0, 0, 0).Shadows);
        Check.AreEqual(LightShadows.None, LightPlan.Shadows(true, 1, true, 200, 205, 1).Shadows);
        Check.AreEqual(LightShadows.None, LightPlan.Shadows(true, 2, false, 0, 1000, 1).Shadows);
    }

    [TestMethod]
    public void AutoShadowsAreOnByDayOffByNightAndFadeAtTheTerminator()
    {
        // The camera 5 m above a 200 m planet; dotted with the sun direction: 1 sun overhead, -1 below.
        Check.AreEqual(LightShadows.Soft, LightPlan.Shadows(true, 2, true, 200, 205, 0.8f).Shadows);
        Check.AreEqual(1f, LightPlan.Shadows(true, 2, true, 200, 205, 0.8f).Strength);
        Check.AreEqual(LightShadows.None, LightPlan.Shadows(true, 2, true, 200, 205, -0.8f).Shadows);
        var (shadows, strength) = LightPlan.Shadows(true, 2, true, 200, 205, 0.0f);
        Check.AreEqual(LightShadows.Soft, shadows);
        Check.IsTrue(strength > 0 && strength < 1);
    }

    [TestMethod]
    public void LightsReleaseWhenTheMainCameraHasNoLocalSystem()
    {
        Check.AreEqual(LightingStep.Update, LightPlan.StepFor(false, true, true));
        Check.AreEqual(LightingStep.Release, LightPlan.StepFor(false, true, false));
        Check.AreEqual(LightingStep.Release, LightPlan.StepFor(true, true, true));
        Check.AreEqual(LightingStep.Skip, LightPlan.StepFor(false, false, false));
    }
}
