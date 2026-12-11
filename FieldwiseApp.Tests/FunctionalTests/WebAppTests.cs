using System.Globalization;
using System.Net;
using FieldwiseApp.Models;
using FieldwiseApp.Services;
using FieldwiseApp.Tests.TestHelpers;

namespace FieldwiseApp.Tests.FunctionalTests;

/// <summary>
/// Black-box tests: send HTTP requests to the running app, like a browser, and check only what comes back
/// (status code and HTML/JSON) against what the app is supposed to do. Each test starts its own app instance,
/// so tests can't affect each other.
/// </summary>
[Trait("Level", "Functional")]
public class WebAppTests
{
    // The same URL the front page form sends for Aarhus + potatoes
    private const string AarhusPotatoes =
        "/Sowing/Results?city.Name=Aarhus&city.Country=Denmark&city.Latitude=56.15674&city.Longitude=10.21076&cropId=1";

    // ---------- Front page ----------

    [Fact]
    public async Task FrontPage_LoadsSuccessfully()
    {
        using FieldwiseAppFactory app = new();

        HttpResponseMessage response = await app.CreateClient().GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("Potatoes")]
    [InlineData("Tomatoes")]
    [InlineData("Spring wheat")]
    [InlineData("Sweet corn")]
    public async Task FrontPage_ListsEveryCrop(string cropName)
    {
        using FieldwiseAppFactory app = new();

        string html = await app.CreateClient().GetStringAsync("/");

        Assert.Contains(cropName, html);
    }

    [Fact]
    public async Task FrontPage_HasRiskSliderFrom1To20()
    {
        using FieldwiseAppFactory app = new();

        string html = await app.CreateClient().GetStringAsync("/");

        Assert.Contains("type=\"range\"", html);
        Assert.Contains("min=\"1\"", html);
        Assert.Contains("max=\"20\"", html);
    }

    // ---------- City search ----------

    [Fact]
    public async Task CitySuggestions_ReturnsMatchingCitiesAsJson()
    {
        using FieldwiseAppFactory app = new();

        HttpResponseMessage response = await app.CreateClient().GetAsync("/City/Suggestions?query=aar");

        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Aarhus", await response.Content.ReadAsStringAsync());
    }

    // ---------- A successful search ----------

    [Fact]
    public async Task ValidSearch_ShowsTheCorrectSowingDate()
    {
        // Arrange
        using FieldwiseAppFactory app = new();
        app.FakeWeather.DaysToReturn = SyntheticWeather.ColdSprings();

        // The date the page should show, worked out directly (potatoes die at −2 °C, 5 % risk)
        Crop potatoes = new() { Name = "Potatoes", KillTemp = -2 };
        DateTime expected = StatisticsService.CalculateStatistics(
            SyntheticWeather.ColdSprings(), potatoes, 0.05, StatisticsService.NextSpringYear(DateTime.Today));

        // Act
        string html = await app.CreateClient().GetStringAsync(AarhusPotatoes + "&risk=5");

        // Assert
        Assert.Contains(expected.ToString("d MMMM", CultureInfo.GetCultureInfo("en-GB")), html);
    }

    [Fact]
    public async Task ResultsPage_CropPickerHasTheChosenCropSelected()
    {
        using FieldwiseAppFactory app = new();
        app.FakeWeather.DaysToReturn = SyntheticWeather.ColdSprings();

        string html = await app.CreateClient().GetStringAsync(AarhusPotatoes.Replace("cropId=1", "cropId=2"));

        Assert.Contains("name=\"cropId\" value=\"2\" checked=\"checked\"", html);
    }

    [Fact]
    public async Task ResultsPage_RiskSliderKeepsTheChosenRisk()
    {
        using FieldwiseAppFactory app = new();
        app.FakeWeather.DaysToReturn = SyntheticWeather.ColdSprings();

        string html = await app.CreateClient().GetStringAsync(AarhusPotatoes + "&risk=12");

        Assert.Contains("12%</output>", html);
    }

    // ---------- Invalid input (real model binding, as typed in the address bar) ----------

    [Theory]
    [InlineData("3,5")]   // decimal comma
    [InlineData("3.5")]   // decimal point
    [InlineData("abc")]   // not a number
    [InlineData("0")]     // just below the minimum
    [InlineData("21")]    // just above the maximum
    public async Task InvalidRisk_ShowsMessageOnFrontPage(string risk)
    {
        using FieldwiseAppFactory app = new();

        HttpResponseMessage response = await app.CreateClient().GetAsync(AarhusPotatoes + "&risk=" + risk);

        string html = await response.Content.ReadAsStringAsync();

        // The client follows the redirect, so we should end on the front page with the message in the error box
        Assert.Equal("/", response.RequestMessage?.RequestUri?.AbsolutePath);
        Assert.Contains("Risk must be", html);
    }

    // Builds a results URL for potatoes with the given coordinates. null leaves that coordinate out of the URL.
    private static string ResultsUrl(string? latitude, string? longitude)
    {
        string url = "/Sowing/Results?city.Name=Aarhus&city.Country=Denmark&cropId=1";
        if (latitude != null) url += "&city.Latitude=" + latitude;
        if (longitude != null) url += "&city.Longitude=" + longitude;
        return url;
    }

    [Theory]
    [InlineData(null, "10.21076")]      // latitude left out
    [InlineData("56.15674", null)]      // longitude left out
    [InlineData(null, null)]            // both left out
    [InlineData("abc", "10.21076")]     // not a number
    [InlineData("91", "10.21076")]      // just above the highest latitude
    [InlineData("-91", "10.21076")]     // just below the lowest latitude
    [InlineData("56.15674", "181")]     // just above the highest longitude
    [InlineData("56.15674", "-181")]    // just below the lowest longitude
    public async Task InvalidCoordinates_ShowMessageOnFrontPage(string? latitude, string? longitude)
    {
        using FieldwiseAppFactory app = new();

        HttpResponseMessage response = await app.CreateClient().GetAsync(ResultsUrl(latitude, longitude));

        string html = await response.Content.ReadAsStringAsync();

        // The client follows the redirect, so we should end on the front page with the message in the error box
        Assert.Equal("/", response.RequestMessage?.RequestUri?.AbsolutePath);
        Assert.Contains("latitude from -90 to 90", html);
        Assert.Equal(0, app.FakeWeather.CallCount);   // rejected before asking the weather service
    }

    [Fact]
    public async Task NoCityFieldsAtAll_ShowsMessageOnFrontPage()
    {
        using FieldwiseAppFactory app = new();

        HttpResponseMessage response = await app.CreateClient().GetAsync("/Sowing/Results?cropId=1");

        string html = await response.Content.ReadAsStringAsync();

        // The client follows the redirect, so we should end on the front page with the message in the error box
        Assert.Equal("/", response.RequestMessage?.RequestUri?.AbsolutePath);
        Assert.Contains("latitude from -90 to 90", html);
    }

    [Theory]
    [InlineData("90", "180")]     // the highest possible coordinates
    [InlineData("-90", "-180")]   // the lowest possible coordinates
    public async Task CoordinatesOnTheLimits_AreAccepted(string latitude, string longitude)
    {
        using FieldwiseAppFactory app = new();
        app.FakeWeather.DaysToReturn = SyntheticWeather.ColdSprings();

        HttpResponseMessage response = await app.CreateClient().GetAsync(ResultsUrl(latitude, longitude));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CityWithoutCountry_IsStillAccepted()
    {
        // Only the coordinates are required, so a place without a country (empty field) still works
        using FieldwiseAppFactory app = new();
        app.FakeWeather.DaysToReturn = SyntheticWeather.ColdSprings();

        HttpResponseMessage response = await app.CreateClient().GetAsync(AarhusPotatoes.Replace("Denmark", ""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UnknownCrop_ShowsMessageOnFrontPage()
    {
        using FieldwiseAppFactory app = new();

        HttpResponseMessage response = await app.CreateClient().GetAsync(AarhusPotatoes.Replace("cropId=1", "cropId=999"));

        string html = await response.Content.ReadAsStringAsync();

        // The client follows the redirect, so we should end on the front page with the message in the error box
        Assert.Equal("/", response.RequestMessage?.RequestUri?.AbsolutePath);
        Assert.Contains("Unknown crop id 999", html);
    }

    // ---------- Searches that can't be calculated: back to the front page with a message ----------

    [Fact]
    public async Task TooManyRequests_ShowsWaitMessageOnFrontPage()
    {
        // Arrange: the weather service answers 429
        using FieldwiseAppFactory app = new();
        app.FakeWeather.ExceptionToThrow = new TooManyRequestsException("429", new HttpRequestException());
        HttpClient browser = app.CreateClient();   // follows redirects and keeps cookies, like a browser

        // Act
        HttpResponseMessage response = await browser.GetAsync(AarhusPotatoes);
        string html = await response.Content.ReadAsStringAsync();

        // Assert: we ended on the front page, and TempData carried the message across the redirect
        Assert.Equal("/", response.RequestMessage?.RequestUri?.AbsolutePath);
        Assert.Contains("getting too many requests right now", html);
    }

    [Fact]
    public async Task NoWeatherData_ShowsFetchFailedMessageOnFrontPage()
    {
        using FieldwiseAppFactory app = new();
        app.FakeWeather.DaysToReturn = [];

        HttpResponseMessage response = await app.CreateClient().GetAsync(AarhusPotatoes);
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal("/", response.RequestMessage?.RequestUri?.AbsolutePath);
        Assert.Contains("Could not fetch weather data for Aarhus", html);
    }

    [Fact]
    public async Task CityThatNeverFreezes_ShowsExplanationOnFrontPage()
    {
        using FieldwiseAppFactory app = new();
        app.FakeWeather.DaysToReturn = SyntheticWeather.MildSprings();

        HttpResponseMessage response = await app.CreateClient().GetAsync(AarhusPotatoes);
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal("/", response.RequestMessage?.RequestUri?.AbsolutePath);
        Assert.Contains("rarely drops to", html);
    }
}
