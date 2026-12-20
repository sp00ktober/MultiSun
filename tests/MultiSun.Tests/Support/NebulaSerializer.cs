using System.Reflection;
using NebulaModel.Logger;
using NebulaModel.Networking;
using NebulaModel.Networking.Serialization;

namespace MultiSun.Tests.Support;

// Nebula's own serializer and packet processor, with a logger that says nothing.
internal static class NebulaSerializer
{
    // The packet as a client receives it, without any registered processor of the assembly.
    public static T RoundTrip<T>(T packet) where T : class, new()
    {
        var processor = NewProcessor();
        T received = null;
        processor.SubscribeReusable<T>(arrived => received = arrived);
        Deliver(processor, packet);
        return received;
    }

    // The packet through the processors that the assembly registers.
    public static void RoundTripThroughProcessors<T>(T packet, Assembly assembly) where T : class, new()
    {
        var processor = NewProcessor();
        PacketUtils.RegisterAllPacketProcessorsInAssembly(assembly, processor, false);
        Deliver(processor, packet);
    }

    private static NebulaNetPacketProcessor NewProcessor()
    {
        Log.Init(new Silent());
        return new NebulaNetPacketProcessor();
    }

    private static void Deliver<T>(NebulaNetPacketProcessor processor, T packet) where T : class, new()
    {
        processor.EnqueuePacketForProcessing(processor.Write(packet), null);
        processor.ProcessPacketQueue();
    }

    private sealed class Silent : ILogger
    {
        public void LogDebug(object data) { }

        public void LogInfo(object data) { }

        public void LogWarning(object data) { }

        public void LogError(object data) { }
    }
}
