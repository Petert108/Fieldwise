using FieldwiseApp.Models;
using FieldwiseApp.Services;
using Microsoft.Extensions.Caching.Memory;

namespace FieldwiseApp.Tests.ServiceTests;

public class CachingWeatherDataServiceTests
{
    private static readonly DateTime EndDate = new(2025, 6, 30);
    private static readonly City Aarhus = new() { Name = "Aarhus", Latitude = 56.15674, Longitude = 10.21076 };
    private static readonly City Lyngby = new() { Name = "DTU Lyngby", Latitude = 55.782074, Longitude = 12.464358 };

    /// <summary>
    /// A fake "real" weather service: no internet, it just returns what we tell it to and counts how often it was asked.
    /// Possible because the proxy takes an IWeatherDataService, not the concrete WeatherDataService.
    /// </summary>
    private sealed class FakeWeatherDataService : IWeatherDataService
    {
        public int CallCount { get; private set; }
        public List<Day> DaysToReturn { get; set; } = [new Day { Date = new DateTime(2020, 1, 1), TempMin = -3 }];
        public Exception? ExceptionToThrow { get; set; }

        public Task<List<Day>> FetchCityHistoricalDataAsync(City city, DateTime endDate)
        {
            CallCount++;
            if (ExceptionToThrow != null)
                throw ExceptionToThrow;
            return Task.FromResult(DaysToReturn);
        }
    }

    private static CachingWeatherDataService CreateProxy(FakeWeatherDataService fake) =>
        new(fake, new MemoryCache(new MemoryCacheOptions()));

    [Fact]
    public async Task SameCityTwice_AsksTheRealServiceOnlyOnce()
    {
        FakeWeatherDataService fake = new();
        CachingWeatherDataService proxy = CreateProxy(fake);

        List<Day> first = await proxy.FetchCityHistoricalDataAsync(Aarhus, EndDate);
        List<Day> second = await proxy.FetchCityHistoricalDataAsync(Aarhus, EndDate);

        Assert.Equal(1, fake.CallCount);
        Assert.Same(first, second); // the second answer came from the cache
    }

    [Fact]
    public async Task DifferentCities_AreCachedSeparately()
    {
        FakeWeatherDataService fake = new();
        CachingWeatherDataService proxy = CreateProxy(fake);

        await proxy.FetchCityHistoricalDataAsync(Aarhus, EndDate);
        await proxy.FetchCityHistoricalDataAsync(Lyngby, EndDate);

        Assert.Equal(2, fake.CallCount);
    }

    [Fact]
    public async Task EmptyResult_IsNotCached()
    {
        // An empty list means the fetch failed, so the next request must try again
        FakeWeatherDataService fake = new() { DaysToReturn = [] };
        CachingWeatherDataService proxy = CreateProxy(fake);

        await proxy.FetchCityHistoricalDataAsync(Aarhus, EndDate);
        await proxy.FetchCityHistoricalDataAsync(Aarhus, EndDate);

        Assert.Equal(2, fake.CallCount);
    }

    [Fact]
    public async Task TooManyRequests_PassesThroughAndIsNotCached()
    {
        FakeWeatherDataService fake = new()
        {
            ExceptionToThrow = new TooManyRequestsException("429", new HttpRequestException())
        };
        CachingWeatherDataService proxy = CreateProxy(fake);

        await Assert.ThrowsAsync<TooManyRequestsException>(() => proxy.FetchCityHistoricalDataAsync(Aarhus, EndDate));

        // Once the limit is over, the next request reaches the real service again
        fake.ExceptionToThrow = null;
        List<Day> days = await proxy.FetchCityHistoricalDataAsync(Aarhus, EndDate);

        Assert.Equal(2, fake.CallCount);
        Assert.NotEmpty(days);
    }
}
