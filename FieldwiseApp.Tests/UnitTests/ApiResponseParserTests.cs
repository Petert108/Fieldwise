using FieldwiseApp.Models;
using FieldwiseApp.Services;

namespace FieldwiseApp.Tests.UnitTests;

/// <summary>
/// The valid cases for ApiResponseParserService: does a correct Open-Meteo answer become the right list of Days?
/// (The invalid cases, null and broken JSON, are in ServiceTests/ApiResponseParserServiceTests.)
/// </summary>
[Trait("Level", "Unit")]
public class ApiResponseParserTests
{
    // The same shape Open-Meteo's archive API answers with, just 3 days long
    private const string ThreeDaysJson = """
        {
          "latitude": 56.15,
          "longitude": 10.21,
          "daily": {
            "time": ["2024-04-01", "2024-04-02", "2024-04-03"],
            "temperature_2m_min": [-2.5, 0.0, 3.1]
          }
        }
        """;

    [Fact]
    public void ParseHistoricalData_ValidJson_GivesOneDayPerDate()
    {
        List<Day> days = ApiResponseParserService.ParseHistoricalData(ThreeDaysJson);

        Assert.Equal(3, days.Count);
    }

    [Fact]
    public void ParseHistoricalData_ValidJson_ReadsTheDates()
    {
        List<Day> days = ApiResponseParserService.ParseHistoricalData(ThreeDaysJson);

        Assert.Equal(new DateTime(2024, 4, 1), days[0].Date);
        Assert.Equal(new DateTime(2024, 4, 3), days[2].Date);
    }

    [Fact]
    public void ParseHistoricalData_ValidJson_ReadsTheTemperaturesIncludingNegativeAndZero()
    {
        List<Day> days = ApiResponseParserService.ParseHistoricalData(ThreeDaysJson);

        Assert.Equal([-2.5, 0.0, 3.1], days.Select(day => day.TempMin));
    }

    [Fact]
    public void ParseHistoricalData_NoDays_GivesEmptyList()
    {
        const string noDaysJson = """{"daily": {"time": [], "temperature_2m_min": []}}""";

        Assert.Empty(ApiResponseParserService.ParseHistoricalData(noDaysJson));
    }

    [Fact]
    public void ParseHistoricalData_MissingDailySection_GivesEmptyList()
    {
        // Valid JSON, but not the shape we expect (e.g. an error answer from the API)
        const string errorJson = """{"error": true, "reason": "Invalid date"}""";

        Assert.Empty(ApiResponseParserService.ParseHistoricalData(errorJson));
    }
}
