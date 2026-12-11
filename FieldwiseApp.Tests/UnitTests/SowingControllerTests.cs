using FieldwiseApp.Controllers;
using FieldwiseApp.Models;
using FieldwiseApp.Repositories;
using FieldwiseApp.Services;
using FieldwiseApp.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace FieldwiseApp.Tests.UnitTests;

/// <summary>
/// Unit tests for SowingController.Results, called as a plain C# method.
/// The weather service is a fake, so no internet is involved: we decide exactly what "Open-Meteo" answers.
/// Test cases are chosen with equivalence classes and boundary values (risk 1–20, crop ids 1–4).
/// </summary>
[Trait("Level", "Unit")]
public class SowingControllerTests
{
    private const int PotatoesId = 1;   // crops.json: Potatoes, killed at −2 °C
    private static readonly City Aarhus = new() { Name = "Aarhus", Latitude = 56.15674, Longitude = 10.21076 };

    // The app's real crops.json, copied next to the tests (see the .csproj)
    private static readonly string CropsFile = Path.Combine(AppContext.BaseDirectory, "TestData", "crops.json");

    private readonly FakeWeatherDataService _fakeWeather = new();
    private readonly SowingController _controller;

    // Runs before EVERY test (like @Before in JUnit), so each test gets a fresh controller and fake
    public SowingControllerTests()
    {
        _controller = new SowingController(_fakeWeather, new CropRepository(CropsFile));
        _controller.TempData = new TempDataDictionary(new DefaultHttpContext(), new FakeTempDataProvider());
    }

    // ---------- Crop id: each valid value and two invalid ones ----------

    [Theory]
    [InlineData(1, "Potatoes")]
    [InlineData(2, "Tomatoes")]
    [InlineData(3, "Spring wheat")]
    [InlineData(4, "Sweet corn")]
    public async Task Results_ValidCropId_ShowsResultForThatCrop(int cropId, string expectedCrop)
    {
        _fakeWeather.DaysToReturn = SyntheticWeather.ColdSprings();

        IActionResult result = await _controller.Results(Aarhus, cropId);

        SowingResult model = Assert.IsType<SowingResult>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(expectedCrop, model.Crop.Name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(999)]
    public async Task Results_UnknownCropId_RedirectsToFrontPageWithMessage(int cropId)
    {
        IActionResult result = await _controller.Results(Aarhus, cropId);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Contains("Unknown crop id", _controller.TempData["SearchError"] as string);
    }

    [Fact]
    public async Task Results_UnknownCropId_DoesNotFetchWeather()
    {
        await _controller.Results(Aarhus, cropId: 999);

        Assert.Equal(0, _fakeWeather.CallCount);
    }

    // ---------- Risk: boundary values around 1 and 20 ----------

    [Theory]
    [InlineData(1)]    // equal to the minimum
    [InlineData(2)]    // just above the minimum
    [InlineData(19)]   // just below the maximum
    [InlineData(20)]   // equal to the maximum
    public async Task Results_RiskInsideRange_IsUsedForTheResult(int risk)
    {
        _fakeWeather.DaysToReturn = SyntheticWeather.ColdSprings();

        IActionResult result = await _controller.Results(Aarhus, PotatoesId, risk);

        SowingResult model = Assert.IsType<SowingResult>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(risk, model.RiskPercent);
    }

    [Theory]
    [InlineData(0)]    // just below the minimum
    [InlineData(21)]   // just above the maximum
    public async Task Results_RiskOutsideRange_RedirectsToFrontPageWithMessage(int risk)
    {
        IActionResult result = await _controller.Results(Aarhus, PotatoesId, risk);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Contains("Risk must be", _controller.TempData["SearchError"] as string);
    }

    [Fact]
    public async Task Results_RiskOutsideRange_DoesNotFetchWeather()
    {
        await _controller.Results(Aarhus, PotatoesId, risk: 21);

        Assert.Equal(0, _fakeWeather.CallCount);
    }

    [Fact]
    public async Task Results_RiskNotAWholeNumber_RedirectsToFrontPageWithMessage()
    {
        // Arrange: this is what model binding does with ?risk=3,5 — it marks "risk" invalid and keeps the default 5
        _controller.ModelState.AddModelError("risk", "The value '3,5' is not valid.");

        // Act
        IActionResult result = await _controller.Results(Aarhus, PotatoesId, StatisticsService.DefaultRiskPercent);

        // Assert
        Assert.IsType<RedirectToActionResult>(result);
        Assert.Contains("Risk must be", _controller.TempData["SearchError"] as string);
    }

    // ---------- City coordinates ----------

    [Theory]
    [InlineData("city.Latitude")]
    [InlineData("city.Longitude")]
    public async Task Results_InvalidCoordinate_RedirectsToFrontPageWithoutFetchingWeather(string field)
    {
        // Arrange: this is what model binding does when a coordinate is missing or out of range (see City)
        _controller.ModelState.AddModelError(field, "Invalid coordinate.");

        // Act
        IActionResult result = await _controller.Results(Aarhus, PotatoesId);

        // Assert
        Assert.IsType<RedirectToActionResult>(result);
        Assert.Contains("latitude from -90 to 90", _controller.TempData["SearchError"] as string);
        Assert.Equal(0, _fakeWeather.CallCount);
    }

    [Fact]
    public async Task Results_RiskLeftOut_UsesDefaultOf5Percent()
    {
        _fakeWeather.DaysToReturn = SyntheticWeather.ColdSprings();

        IActionResult result = await _controller.Results(Aarhus, PotatoesId);

        SowingResult model = Assert.IsType<SowingResult>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(5, model.RiskPercent);
    }

    // ---------- What the weather service answers ----------

    [Fact]
    public async Task Results_TooManyRequests_RedirectsToFrontPage()
    {
        _fakeWeather.ExceptionToThrow = new TooManyRequestsException("429", new HttpRequestException());

        IActionResult result = await _controller.Results(Aarhus, PotatoesId);

        RedirectToActionResult redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Home", redirect.ControllerName);
        Assert.Equal("Index", redirect.ActionName);
    }

    [Fact]
    public async Task Results_TooManyRequests_TellsUserToWait()
    {
        _fakeWeather.ExceptionToThrow = new TooManyRequestsException("429", new HttpRequestException());

        await _controller.Results(Aarhus, PotatoesId);

        Assert.Contains("Please wait a minute", _controller.TempData["SearchError"] as string);
    }

    [Fact]
    public async Task Results_NoWeatherData_TellsUserFetchFailed()
    {
        _fakeWeather.DaysToReturn = [];

        IActionResult result = await _controller.Results(Aarhus, PotatoesId);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Contains("Could not fetch weather data for Aarhus", _controller.TempData["SearchError"] as string);
    }

    [Fact]
    public async Task Results_CityThatNeverFreezes_TellsUserThereIsNotEnoughData()
    {
        _fakeWeather.DaysToReturn = SyntheticWeather.MildSprings();

        IActionResult result = await _controller.Results(Aarhus, PotatoesId);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Contains("rarely drops to", _controller.TempData["SearchError"] as string);
    }

    // ---------- A normal successful search ----------

    [Fact]
    public async Task Results_ValidSearch_ShowsTheCity()
    {
        _fakeWeather.DaysToReturn = SyntheticWeather.ColdSprings();

        IActionResult result = await _controller.Results(Aarhus, PotatoesId);

        SowingResult model = Assert.IsType<SowingResult>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Aarhus", model.City.Name);
    }

    [Fact]
    public async Task Results_ValidSearch_GivesThePageAllCropsForTheCropPicker()
    {
        _fakeWeather.DaysToReturn = SyntheticWeather.ColdSprings();

        IActionResult result = await _controller.Results(Aarhus, PotatoesId);

        IReadOnlyList<Crop> crops = Assert.IsAssignableFrom<IReadOnlyList<Crop>>(Assert.IsType<ViewResult>(result).ViewData["Crops"]);
        Assert.Equal(4, crops.Count);
    }

    [Fact]
    public async Task Results_ValidSearch_FetchesWeatherOnce()
    {
        _fakeWeather.DaysToReturn = SyntheticWeather.ColdSprings();

        await _controller.Results(Aarhus, PotatoesId);

        Assert.Equal(1, _fakeWeather.CallCount);
    }
}
