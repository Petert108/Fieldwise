using FieldwiseApp.Models;
using FieldwiseApp.Services;

namespace FieldwiseApp.Tests.IntegrationTests;

/// <summary>
/// The whole calculation with nothing faked: real Open-Meteo, real parser, real statistics.
/// Slow (80 years of data over the internet) and needs internet, which is why it is an integration test.
/// </summary>
[Trait("Level", "Integration")]
public class RealWeatherPipelineTests
{
    [Fact]
    public async Task AarhusPotatoes_RealWeatherHistory_GivesASowingDateInSpring()
    {
        // Arrange: the real servic
        // e, exactly like the app uses it
        WeatherDataService weatherService = new(new HttpClient());
        City aarhus = new() { Name = "Aarhus", Country = "Denmark", Latitude = 56.15674, Longitude = 10.21076 };
        Crop potatoes = new() { Name = "Potatoes", KillTemp = -2 };
        DateTime endDate = new(2025, 6, 30);   // fixed, so the test always asks for the same data

        // Act
        List<Day> days = await weatherService.FetchCityHistoricalDataAsync(aarhus, endDate);
        DateTime sowingDate = StatisticsService.CalculateStatistics(days, potatoes, 0.05, 2027);

        // Assert: not an exact day (Open-Meteo can correct old data), but a plausible Danish potato date
        Assert.InRange(sowingDate, new DateTime(2027, 4, 1), new DateTime(2027, 5, 31));
    }
}
