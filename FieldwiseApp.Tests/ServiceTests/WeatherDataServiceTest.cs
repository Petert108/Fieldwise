using System.Net.Http;
using FieldwiseApp.Models;
using FieldwiseApp.Services;

namespace FieldwiseApp.Tests.ServiceTests;

public class WeatherDataServiceTests
{
    private readonly HttpClient _client;
    private readonly WeatherDataService weatherDataService;

    // A fixed end date, so the tests always ask for the same data.
    private static readonly DateTime EndDate = new(2025, 6, 30);

    public WeatherDataServiceTests()
    {
        _client = new HttpClient();
        weatherDataService = new WeatherDataService(_client);
    }

    [Fact]

    [Trait("Level", "Integration")]
    public async Task FetchCityHistoricalDataAsync_ReturnsExpectedData()
    {
        // Arrange
        City testCity = new City
        {
            Name = "Test City",
            Latitude = 12.34,
            Longitude = 56.78
        };

        // Act
        List<Day> result = await weatherDataService.FetchCityHistoricalDataAsync(testCity, EndDate);

        // Assert
        Assert.NotNull(result);
        Assert.IsType<List<Day>>(result);
        Assert.True(result.Count > 0);
    }

    [Fact]

    [Trait("Level", "Integration")]
    public async Task FetchCityHistoricalDataForDtuLyngbyAsync_MatchesFirst50ExpectedRecords()
    {
        // Arrange
        City dtuLyngby = new City
        {
            Name = "DTU Lyngby",
            Latitude = 55.782074,
            Longitude = 12.464358
        };

        string expectedJson = await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "TestData", "dtu-lyngby-first-50.json")
        );
        
        List<Day> expected = ApiResponseParserService.ParseHistoricalData(expectedJson);

        // Act
        List<Day> result = await weatherDataService.FetchCityHistoricalDataAsync(dtuLyngby, EndDate);

        // Assert
        Assert.Equal(50, expected.Count);
        Assert.NotNull(result);
        Assert.True(result.Count >= expected.Count);

        for (int index = 0; index < expected.Count; index++)
        {
            Assert.Equal(expected[index].Date, result[index].Date);
            Assert.Equal(expected[index].TempMin, result[index].TempMin, precision: 1);
        }
    }

    [Fact]

    [Trait("Level", "Unit")]
    public Task FetchCityHistoricalDataAsync_ReturnsEmptyList_WhenHttpRequestFails() =>
        AssertReturnsEmptyListWhenExceptionOccursAsync(new HttpRequestException("Request failed."));

    [Fact]

    [Trait("Level", "Unit")]
    public Task FetchCityHistoricalDataAsync_ReturnsEmptyList_WhenUnexpectedExceptionOccurs() =>
        AssertReturnsEmptyListWhenExceptionOccursAsync(new InvalidOperationException("Unexpected failure."));

    [Fact]

    [Trait("Level", "Unit")]
    public async Task FetchCityHistoricalDataAsync_ReturnsEmptyList_WhenCityIsNull()
    {
        List<Day> result = await weatherDataService.FetchCityHistoricalDataAsync(null!, EndDate);

        Assert.Empty(result);
    }

    [Fact]

    [Trait("Level", "Unit")]
    public async Task FetchCityHistoricalDataAsync_ThrowsTooManyRequests_WhenApiAnswers429()
    {
        // Unlike the other failures, a 429 must NOT become an empty list: the controller needs to know the reason
        HttpClient httpClient = new HttpClient(new StatusCodeHttpMessageHandler(System.Net.HttpStatusCode.TooManyRequests));
        WeatherDataService service = new WeatherDataService(httpClient);
        City city = new City { Name = "DTU Lyngby", Latitude = 55.782074, Longitude = 12.464358 };

        await Assert.ThrowsAsync<TooManyRequestsException>(() => service.FetchCityHistoricalDataAsync(city, EndDate));

        httpClient.Dispose();
    }

    private async Task AssertReturnsEmptyListWhenExceptionOccursAsync(Exception exception)
    {
        HttpClient httpClient = new HttpClient(new ThrowingHttpMessageHandler(exception));
        WeatherDataService service = new WeatherDataService(httpClient);
        City city = new City
        {
            Name = "DTU Lyngby",
            Latitude = 55.782074,
            Longitude = 12.464358
        };

        List<Day> result = await service.FetchCityHistoricalDataAsync(city, EndDate);

        httpClient.Dispose();
        Assert.Empty(result);
    }


    // CREATED BY AI - created a custom HttpMessageHandler that throws an exception to simulate HTTP request failures.
    private sealed class ThrowingHttpMessageHandler(Exception exception) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromException<HttpResponseMessage>(exception);
    }

    // Answers every request with the given status code (e.g. 429), like a real server would.
    private sealed class StatusCodeHttpMessageHandler(System.Net.HttpStatusCode statusCode) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(statusCode));
    }
}
