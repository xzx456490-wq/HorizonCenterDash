using HorizonCenterDash.Calibration;

namespace HorizonCenterDash.Tests;

public sealed class RedZoneProfileStoreTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), $"horizon-red-zone-{Guid.NewGuid():N}");

    [Fact]
    public void SaveAndTryGet_RoundTripsPerVehicleAndEngineProfile()
    {
        Directory.CreateDirectory(directory);
        var store = new RedZoneProfileStore(Path.Combine(directory, "profiles.json"));

        store.Save(1234, 9200, 7700);

        Assert.True(store.TryGet(1234, 9200, out var redZoneStart));
        Assert.Equal(7700, redZoneStart);
        Assert.False(store.TryGet(1234, 9500, out _));
    }


    [Fact]
    public void GetOrDefault_ReturnsFallbackWhenVehicleHasNoProfile()
    {
        var store = new RedZoneProfileStore(Path.Combine(directory, "profiles.json"));

        Assert.Equal(-1, store.GetOrDefault(5678, 9200, -1));
    }

    [Fact]
    public void GetOrDefault_ReturnsSavedCalibrationWhenProfileExists()
    {
        var store = new RedZoneProfileStore(Path.Combine(directory, "profiles.json"));
        store.Save(5678, 9200, 7800);

        Assert.Equal(7800, store.GetOrDefault(5678, 9200, -1));
    }

    [Fact]
    public void GetOrDefault_RejectsCorruptZeroRpmProfile()
    {
        var store = new RedZoneProfileStore(Path.Combine(directory, "profiles.json"));
        store.Save(5678, 9200, 0);

        Assert.Equal(-1, store.GetOrDefault(5678, 9200, -1));
    }
    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }
}