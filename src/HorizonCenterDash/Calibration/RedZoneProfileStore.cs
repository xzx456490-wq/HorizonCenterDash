using System.Globalization;
using System.IO;
using System.Text.Json;

namespace HorizonCenterDash.Calibration;

public sealed class RedZoneProfileStore
{
    private readonly string path;
    private readonly Dictionary<string, float> profiles;

    public RedZoneProfileStore(string path)
    {
        this.path = path;
        profiles = Load(path);
    }

    public bool TryGet(int carOrdinal, float engineMaximumRpm, out float redZoneStartRpm) =>
        profiles.TryGetValue(BuildKey(carOrdinal, engineMaximumRpm), out redZoneStartRpm);

    public float GetOrDefault(int carOrdinal, float engineMaximumRpm, float fallback)
    {
        if (!TryGet(carOrdinal, engineMaximumRpm, out var redZoneStartRpm))
        {
            return fallback;
        }

        var displayMaximumRpm = ScreenRedZoneCalibrationService.TachometerDisplayMaximum(engineMaximumRpm);
        return RedZoneArcDetector.IsPlausible(redZoneStartRpm, displayMaximumRpm)
            ? redZoneStartRpm
            : fallback;
    }

    public void Save(int carOrdinal, float engineMaximumRpm, float redZoneStartRpm)
    {
        profiles[BuildKey(carOrdinal, engineMaximumRpm)] = redZoneStartRpm;
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(profiles, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string BuildKey(int carOrdinal, float engineMaximumRpm)
    {
        var roundedMaximum = (int)Math.Round(engineMaximumRpm / 50d) * 50;
        return string.Create(CultureInfo.InvariantCulture, $"{carOrdinal}:{roundedMaximum}");
    }

    private static Dictionary<string, float> Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return [];
            }

            return JsonSerializer.Deserialize<Dictionary<string, float>>(File.ReadAllText(path)) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
        catch (IOException)
        {
            return [];
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
    }
}