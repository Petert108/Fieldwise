using FieldwiseApp.Models;
using FieldwiseApp.Repositories;

namespace FieldwiseApp.Tests.ServiceTests;

[Trait("Level", "Integration")]
public class CropRepositoryTests
{
    // The real crops.json from the app, copied into the test output folder (see the .csproj).
    private static readonly string CropsFile = Path.Combine(AppContext.BaseDirectory, "TestData", "crops.json");

    [Fact]
    public void GetAll_LoadsCropsFromFile()
    {
        CropRepository repository = new(CropsFile);

        Assert.NotEmpty(repository.GetAll());
    }

    [Fact]
    public void EveryCrop_HasUniqueIdNameAndKillTemp()
    {
        CropRepository repository = new(CropsFile);
        IReadOnlyList<Crop> crops = repository.GetAll();

        Assert.Equal(crops.Count, crops.Select(crop => crop.Id).Distinct().Count());
        Assert.All(crops, crop => Assert.False(string.IsNullOrWhiteSpace(crop.Name)));
        Assert.All(crops, crop => Assert.NotNull(crop.KillTemp));
    }

    [Fact]
    public void GetById_ReturnsMatchingCrop_OrNullIfUnknown()
    {
        CropRepository repository = new(CropsFile);

        Assert.Equal("Potatoes", repository.GetById(1)?.Name);
        Assert.Null(repository.GetById(999));
    }
}
