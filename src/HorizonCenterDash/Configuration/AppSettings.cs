using System.IO;
using System.Text.Json;

namespace HorizonCenterDash.Configuration;

public sealed record AppSettings
{
    public const string DefaultListenAddress = "127.0.0.1";
    public const int DefaultUdpPort = 20777;

    public string ListenAddress { get; init; } = DefaultListenAddress;
    public int UdpPort { get; init; } = DefaultUdpPort;
    public double Width { get; init; } = 960;
    public double BottomMargin { get; init; } = 24;
    public double Opacity { get; init; } = 0.94;
    public int RefreshRate { get; init; } = 240;
    public int TelemetryTimeoutMs { get; init; } = 1000;
    public int CalibrationOffsetRpm { get; init; }
    public bool DemoMode { get; init; }

    public static AppSettings Load(string path)
    {
        if (!File.Exists(path))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(path);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            });
            return Sanitize(loaded ?? new AppSettings());
        }
        catch (JsonException)
        {
            return new AppSettings();
        }
        catch (IOException)
        {
            return new AppSettings();
        }
        catch (UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    private static AppSettings Sanitize(AppSettings settings) => settings with
    {
        ListenAddress = settings.ListenAddress == DefaultListenAddress ? settings.ListenAddress : DefaultListenAddress,
        UdpPort = settings.UdpPort is >= 1024 and <= 65535 ? settings.UdpPort : DefaultUdpPort,
        Width = Math.Clamp(settings.Width, 480, 1600),
        BottomMargin = Math.Clamp(settings.BottomMargin, 0, 200),
        Opacity = Math.Clamp(settings.Opacity, 0.2, 1),
        RefreshRate = Math.Clamp(settings.RefreshRate, 30, 240),
        TelemetryTimeoutMs = Math.Clamp(settings.TelemetryTimeoutMs, 250, 5000),
        CalibrationOffsetRpm = Math.Clamp(settings.CalibrationOffsetRpm, -1000, 1000),
    };
}