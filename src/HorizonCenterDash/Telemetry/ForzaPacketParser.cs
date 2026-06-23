using System.Buffers.Binary;

namespace HorizonCenterDash.Telemetry;

public static class ForzaPacketParser
{
    public const int PacketLength = 324;

    public static bool TryParse(ReadOnlySpan<byte> packet, out ForzaTelemetry telemetry)
    {
        telemetry = default;
        if (packet.Length < PacketLength)
        {
            return false;
        }

        var isRaceOn = BinaryPrimitives.ReadInt32LittleEndian(packet) != 0;
        var maximumRpm = ReadSingle(packet, 8);
        var idleRpm = ReadSingle(packet, 12);
        var currentRpm = ReadSingle(packet, 16);

        if (isRaceOn && !AreRpmValuesValid(maximumRpm, idleRpm, currentRpm))
        {
            return false;
        }

        var carOrdinal = BinaryPrimitives.ReadInt32LittleEndian(packet[212..]);
        telemetry = new ForzaTelemetry(isRaceOn, maximumRpm, idleRpm, currentRpm, packet[319], carOrdinal);
        return true;
    }

    private static float ReadSingle(ReadOnlySpan<byte> packet, int offset) =>
        BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(packet[offset..]));

    private static bool AreRpmValuesValid(float maximumRpm, float idleRpm, float currentRpm) =>
        float.IsFinite(maximumRpm) &&
        float.IsFinite(idleRpm) &&
        float.IsFinite(currentRpm) &&
        maximumRpm is >= 500 and <= 30_000 &&
        idleRpm is >= 0 and <= 8_000 &&
        currentRpm >= 0 &&
        currentRpm <= maximumRpm * 1.25f;
}