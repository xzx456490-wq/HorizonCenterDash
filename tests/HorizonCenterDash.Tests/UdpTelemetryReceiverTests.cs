using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using HorizonCenterDash.Telemetry;

namespace HorizonCenterDash.Tests;

public sealed class UdpTelemetryReceiverTests
{
    [Fact]
    public async Task RunAsync_PublishesValidLoopbackPacket()
    {
        await using var receiver = new UdpTelemetryReceiver("127.0.0.1", 0);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var received = new TaskCompletionSource<ForzaTelemetry>(TaskCreationOptions.RunContinuationsAsynchronously);
        receiver.TelemetryReceived += (_, telemetry) => received.TrySetResult(telemetry);
        var receiveLoop = receiver.RunAsync(cancellation.Token);
        using var sender = new UdpClient();
        var packet = CreatePacket(8500, 6100, 4);

        await sender.SendAsync(packet, new IPEndPoint(IPAddress.Loopback, receiver.LocalPort));
        var telemetry = await received.Task.WaitAsync(cancellation.Token);
        await cancellation.CancelAsync();
        await receiveLoop;

        Assert.Equal(6100f, telemetry.CurrentEngineRpm);
        Assert.Equal((byte)4, telemetry.Gear);
    }

    private static byte[] CreatePacket(float maximumRpm, float currentRpm, byte gear)
    {
        var packet = new byte[ForzaPacketParser.PacketLength];
        BinaryPrimitives.WriteInt32LittleEndian(packet, 1);
        WriteSingle(packet, 8, maximumRpm);
        WriteSingle(packet, 12, 900);
        WriteSingle(packet, 16, currentRpm);
        packet[319] = gear;
        return packet;
    }

    private static void WriteSingle(Span<byte> packet, int offset, float value) =>
        BinaryPrimitives.WriteInt32LittleEndian(packet[offset..], BitConverter.SingleToInt32Bits(value));
}