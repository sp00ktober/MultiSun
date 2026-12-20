namespace MultiSun.Nebula;

// The host's tick when it exports the sphere of StarIndex, sent ahead of the sphere's data.
public class SphereTickPacket
{
    public int StarIndex { get; set; }
    public long Tick { get; set; }
}
