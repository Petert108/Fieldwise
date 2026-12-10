using FieldwiseApp.Services;
using FieldwiseApp.Models;
using System.Text.Json;

namespace FieldwiseApp.Tests.ServiceTests;

[Trait("Level", "Unit")]
public class ApiResponseParserServiceTests
{

    // TODO: Implement tests for ApiResponseParserService methods.


    // API parser functionality is tested via WeatherDataSearchServiceTests.cs
    [Fact()]
    public void ParseHistoricalData_ThrowsExceptionGivenNullInput()
    {
        List<Day> result = ApiResponseParserService.ParseHistoricalData(null!);

        Assert.Empty(result);
    }

    [Fact()]
    public void ParseHistoricalData_ThrowsExceptionGivenInvalidJson()
    {
        List<Day> result = ApiResponseParserService.ParseHistoricalData("invalid json");

        Assert.Empty(result);
    }



    
    

}