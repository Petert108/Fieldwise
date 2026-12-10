using FieldwiseApp.Models;
using FieldwiseApp.Services;

namespace FieldwiseApp.Tests.TestHelpers;

/// <summary>
/// A fake weather service: no internet, it just returns what we tell it to and counts how often it was asked.
/// Works anywhere an IWeatherDataService is expected (the caching proxy, the controller).
/// </summary>
public class FakeWeatherDataService : IWeatherDataService
{
    public int CallCount { get; private set; }
    public List<Day> DaysToReturn { get; set; } = [new Day { Date = new DateTime(2020, 1, 1), TempMin = -3 }];
    public Exception? ExceptionToThrow { get; set; }

    public Task<List<Day>> FetchCityHistoricalDataAsync(City city, DateTime endDate)
    {
        CallCount++;
        if (ExceptionToThrow != null)
        {
            throw ExceptionToThrow;
        }
        return Task.FromResult(DaysToReturn);
    }
}
