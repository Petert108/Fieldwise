using FieldwiseApp.Models;
using FieldwiseApp.Services;

namespace FieldwiseApp.Tests.ServiceTests;

public class CropServiceTests
{
    // The real crops.json from the app, copied into the test output folder (see the .csproj).
    private static readonly string CropsFile = Path.Combine(AppContext.BaseDirectory, "TestData", "crops.json");

    [Fact]
    public void GetAll_LoadsCropsFromFile()
    {
        CropService service = new(CropsFile);

        Assert.NotEmpty(service.GetAll());
    }

    [Fact]
    public void EveryCrop_HasUniqueIdNameAndKillTemp()
    {
        CropService service = new(CropsFile);
        IReadOnlyList<Crop> crops = service.GetAll();

        Assert.Equal(crops.Count, crops.Select(crop => crop.Id).Distinct().Count());
        Assert.All(crops, crop => Assert.False(string.IsNullOrWhiteSpace(crop.Name)));
        Assert.All(crops, crop => Assert.NotNull(crop.KillTemp));
    }

    [Fact]
    public void GetById_ReturnsMatchingCrop_OrNullIfUnknown()
    {
        CropService service = new(CropsFile);

        Assert.Equal("Potatoes", service.GetById(1)?.Name);
        Assert.Null(service.GetById(999));
    }
}
