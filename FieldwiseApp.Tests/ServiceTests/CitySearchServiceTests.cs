using FieldwiseApp.Models;
using FieldwiseApp.Services;

namespace FieldwiseApp.Tests.ServiceTests;

public class CitySearchServiceTests
{
    private readonly CitySearchService citySearchService;

    public CitySearchServiceTests()
    {
        citySearchService = new CitySearchService(new HttpClient());
    }

    [Fact]

    [Trait("Level", "Integration")]
    public async Task GetCitySuggestionsAsync_ReturnsExpectedSuggestions()
    {
        // Arrange
        string correctCityName = "New York";
        
        // Act
        List<City> suggestions = await citySearchService.GetCitySuggestionsAsync(correctCityName);

        // Assert
        Assert.NotNull(suggestions);
        Assert.True(suggestions.Count > 0);
        Assert.Contains(suggestions, city => city.Name.Equals("New York", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]

    [Trait("Level", "Integration")]
    public async Task GetCitySuggestionsAsync_ReturnsEmptyListForInvalidCity()
    {
        // Arrange
        string invalidCityName = "InvalidCityNameThatDoesNotExist";

        // Act
        List<City> suggestions = await citySearchService.GetCitySuggestionsAsync(invalidCityName);

        // Assert
        Assert.NotNull(suggestions);
        Assert.Empty(suggestions);
    }

    [Fact]

    [Trait("Level", "Unit")]
    public async Task GetCitySuggestionsAsync_ReturnsEmptyList_WhenResponseIsInvalidJson()
    {
        // Arrange
        HttpClient httpClient = new(new ThrowingHttpMessageHandler(new System.Text.Json.JsonException("Invalid JSON.")));
        CitySearchService service = new(httpClient);

        // Act
        List<City> suggestions = await service.GetCitySuggestionsAsync("New York");

        // Assert
        Assert.NotNull(suggestions);
        Assert.Empty(suggestions);
    }

    [Fact]

    [Trait("Level", "Unit")]
    public async Task GetCitySuggestionsAsync_ReturnsEmptyList_WhenHttpRequestFails()
    {
        // Arrange
        HttpClient httpClient = new(new ThrowingHttpMessageHandler(new HttpRequestException("Request failed.")));
        CitySearchService service = new(httpClient);

        // Act
        List<City> suggestions = await service.GetCitySuggestionsAsync("New York");

        // Assert
        Assert.Empty(suggestions);
        httpClient.Dispose();
    }

    [Fact]

    [Trait("Level", "Unit")]
    public async Task GetCitySuggestionsAsync_ReturnsEmptyList_WhenExceptionIsThrown()
    {
        // Arrange
        HttpClient httpClient = new(new ThrowingHttpMessageHandler(new Exception("Unexpected error.")));
        CitySearchService service = new(httpClient);

        // Act
        List<City> suggestions = await service.GetCitySuggestionsAsync("New York");

        // Assert
        Assert.Empty(suggestions);
        httpClient.Dispose();
    }

    private sealed class ThrowingHttpMessageHandler(Exception exception) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromException<HttpResponseMessage>(exception);
    }
}