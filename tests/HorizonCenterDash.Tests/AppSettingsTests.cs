using HorizonCenterDash.Configuration;

namespace HorizonCenterDash.Tests;

public sealed class AppSettingsTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), $"horizon-dash-{Guid.NewGuid():N}");

    [Fact]
    public void Load_ReturnsSafeDefaultsWhenFileDoesNotExist()
    {
        var settings = AppSettings.Load(Path.Combine(directory, "missing.json"));

        Assert.Equal("127.0.0.1", settings.ListenAddress);
        Assert.Equal(20777, settings.UdpPort);
        Assert.Equal(960, settings.Width);
        Assert.Equal(240, settings.RefreshRate);
    }

    [Fact]
    public void Load_ClampsUntrustedConfigurationValues()
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "appsettings.json");
        File.WriteAllText(path, """
            {
              "listenAddress": "0.0.0.0",
              "udpPort": 99999,
              "width": 9999,
              "bottomMargin": -50,
              "opacity": 8,
              "refreshRate": 1000
            }
            """);

        var settings = AppSettings.Load(path);

        Assert.Equal("127.0.0.1", settings.ListenAddress);
        Assert.Equal(20777, settings.UdpPort);
        Assert.Equal(1600, settings.Width);
        Assert.Equal(0, settings.BottomMargin);
        Assert.Equal(1, settings.Opacity);
        Assert.Equal(240, settings.RefreshRate);
    }


    [Fact]
    public void Load_ReadsAndClampsCalibrationOffsetRpm()
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "appsettings.json");
        File.WriteAllText(path, """
            {
              "calibrationOffsetRpm": 2500
            }
            """);

        var settings = AppSettings.Load(path);

        Assert.Equal(1000, settings.CalibrationOffsetRpm);
    }
    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }
}