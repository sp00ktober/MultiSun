using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MultiSun.Lighting;
using MultiSun.Suns;
using UnityEngine;

namespace MultiSun.Tests.Lighting;

[TestClass]
public class SunInputsTests
{
    // Stands for Color.linear, which needs the engine.
    private static Color Squared(Color color) => new(color.r * color.r, color.g * color.g, color.b * color.b, color.a);

    private static ShadedSun SunOf(Vector3 direction, float weight, float shade) =>
        new(direction, weight, new Color(shade, 0, 0), new Color(0, shade, 0), new Color(0, 0, shade), new Color(0.5f, 0.5f, 0.5f), new Color(1, 1, 1));

    [TestMethod]
    public void DirectionsCarryTheirWeightInW()
    {
        var arrays = new SunArrays();
        Check.AreEqual(2, SunInputs.Pack(new[] { SunOf(Vector3.up, 1, 1), SunOf(Vector3.right, 0.3f, 2) }, Quaternion.identity, arrays, Squared));
        Check.AreEqual(new Vector4(0, 1, 0, 1), arrays.Directions[0]);
        Check.AreEqual(new Vector4(1, 0, 0, 0.3f), arrays.Directions[1]);
    }

    [TestMethod]
    public void EntriesPastTheSunsAreZero()
    {
        var arrays = new SunArrays();
        SunInputs.Pack(new[] { SunOf(Vector3.up, 1, 1), SunOf(Vector3.right, 1, 1), SunOf(Vector3.forward, 1, 1) }, Quaternion.identity, arrays, Squared);
        SunInputs.Pack(new[] { SunOf(Vector3.up, 1, 1) }, Quaternion.identity, arrays, Squared);
        for (var sun = 1; sun < SunRegistry.MaxSuns; sun++)
            Check.AreEqual(Vector4.zero, arrays.Directions[sun]);
        Check.AreEqual(Vector4.zero, arrays.Sunset0[1]);
        Check.AreEqual(Vector4.zero, arrays.AtmosphereColors[1]);
    }

    [TestMethod]
    public void DirectionsTurnIntoTheFrameButKeepTheirWeight()
    {
        var arrays = new SunArrays();
        var quarterAboutZ = new Quaternion(0, 0, Mathf.Sin(Mathf.PI / 4), Mathf.Cos(Mathf.PI / 4)); // x -> y
        SunInputs.Pack(new[] { SunOf(Vector3.right, 0.5f, 1) }, quarterAboutZ, arrays, Squared);
        Check.AreEqual(0f, arrays.Directions[0].x, 1e-6);
        Check.AreEqual(1f, arrays.Directions[0].y, 1e-6);
        Check.AreEqual(0.5f, arrays.Directions[0].w);
    }

    [TestMethod]
    public void AtmosphereColoursGoInLinearAndSunsetColoursAsSet()
    {
        var arrays = new SunArrays();
        SunInputs.Pack(new[] { SunOf(Vector3.up, 1, 0.5f) }, Quaternion.identity, arrays, Squared);
        Check.AreEqual(new Vector4(0.5f, 0, 0, 1), arrays.Sunset0[0]);
        Check.AreEqual(0.25f, arrays.AtmosphereColors[0].x, 1e-6);
        Check.AreEqual(1f, arrays.SunriseColors[0].x, 1e-6);
    }

    [TestMethod]
    public void NoSunsOrTooManyIsRefused()
    {
        var arrays = new SunArrays();
        Check.ThrowsException<ArgumentException>(() => SunInputs.Pack(Array.Empty<ShadedSun>(), Quaternion.identity, arrays, Squared));
        var many = new ShadedSun[SunRegistry.MaxSuns + 1];
        Array.Fill(many, SunOf(Vector3.up, 1, 1));
        Check.ThrowsException<ArgumentException>(() => SunInputs.Pack(many, Quaternion.identity, arrays, Squared));
    }

    [TestMethod]
    public void ArraysAreAsLongAsTheRegistryAllows()
    {
        var arrays = new SunArrays();
        Check.AreEqual(SunRegistry.MaxSuns, arrays.Directions.Length);
        Check.AreEqual(SunRegistry.MaxSuns, arrays.SunriseColors.Length);
    }
}
