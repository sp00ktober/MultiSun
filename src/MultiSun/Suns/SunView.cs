namespace MultiSun.Suns;

// One sun as seen from a point: lighting and power read this, never the positions themselves.
public readonly struct SunView
{
    public SunView(StarData star, VectorLF3 direction, double flux, float weight)
    {
        Star = star;
        Direction = direction;
        Flux = flux;
        Weight = weight;
    }

    public StarData Star { get; }
    public VectorLF3 Direction { get; } // unit, universe frame, from the point toward the sun
    public double Flux { get; }         // luminosity / distance^2, distance in AU
    public float Weight { get; }        // Flux relative to the brightest sun at this point, which has 1
}
