using System.Buffers.Binary;
using HorizonCenterDash.Telemetry;

namespace HorizonCenterDash.Tests;

public sealed class ForzaPacketParserTests
{
    [Fact]
    public void TryParse_ReadsFh6RpmAndGearOffsets()
    {
        var packet = new byte[324];
        WriteInt32(packet, 0, 1);
        WriteSingle(packet, 8, 8500f);
        WriteSingle(packet, 12, 900f);
        WriteSingle(packet, 16, 6240f);

        WriteInt32(packet, 212, 1234);
        packet[319] = 4;

        var parsed = ForzaPacketParser.TryParse(packet, out var telemetry);

        Assert.True(parsed);
        Assert.True(telemetry.IsRaceOn);
        Assert.Equal(8500f, telemetry.EngineMaxRpm);
        Assert.Equal(900f, telemetry.EngineIdleRpm);
        Assert.Equal(6240f, telemetry.CurrentEngineRpm);
        Assert.Equal(1234, telemetry.CarOrdinal);

        Assert.Equal((byte)4, telemetry.Gear);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(323)]
    public void TryParse_RejectsPacketsShorterThanFh6Packet(int packetLength)
    {
        var parsed = ForzaPacketParser.TryParse(new byte[packetLength], out _);

        Assert.False(parsed);
    }

    [Fact]
    public void TryParse_RejectsNonFiniteOrImpossibleRpmValues()
    {
        var packet = new byte[324];
        WriteInt32(packet, 0, 1);
        WriteSingle(packet, 8, float.NaN);
        WriteSingle(packet, 16, 7000f);

        Assert.False(ForzaPacketParser.TryParse(packet, out _));

        WriteSingle(packet, 8, 8500f);
        WriteSingle(packet, 16, 100_000f);

        Assert.False(ForzaPacketParser.TryParse(packet, out _));
    }

    private static void WriteSingle(Span<byte> packet, int offset, float value) =>
        BinaryPrimitives.WriteInt32LittleEndian(packet[offset..], BitConverter.SingleToInt32Bits(value));

    private static void WriteInt32(Span<byte> packet, int offset, int value) =>
        BinaryPrimitives.WriteInt32LittleEndian(packet[offset..], value);
}

