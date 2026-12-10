using System.Globalization;
using FieldwiseApp.Models;
using Microsoft.Extensions.Caching.Memory;

namespace FieldwiseApp.Services;

/// <summary>
/// PROXY PATTERN: stands in for the real weather service (same interface) and adds a cache in front of it.
/// The first time a city is asked for, it asks the real service and remembers the answer. After that the same
/// city is answered from memory: instant, and no new Open-Meteo request (so no 429 when changing the risk).
/// </summary>
/// <param name="realService">The service that actually fetches (WeatherDataService). Typed as the interface,
/// so tests can pass in a fake one.</param>
/// <param name="cache">ASP.NET's built-in memory cache, shared by the whole app.</param>
public class CachingWeatherDataService(IWeatherDataService realService, IMemoryCache cache) : IWeatherDataService
{
    private readonly IWeatherDataService _realService = realService;
    private readonly IMemoryCache _cache = cache;

    // How long a city's data is remembered. The history only changes once a year (when a new spring is complete),
    // so one day is plenty, and it stops the memory from filling up with cities forever.
    private static readonly TimeSpan CacheDuration = TimeSpan.FromDays(1);

    public async Task<List<Day>> FetchCityHistoricalDataAsync(City city, DateTime endDate)
    {
        string key = CacheKey(city, endDate);

        // TryGetValue = "is the key there? then give me the value" in one call and then "out" fills in cachedDays
        // everyone gets the SAME list object back, so callers must only read it, never change it.
        if (_cache.TryGetValue(key, out List<Day>? cachedDays) && cachedDays != null)
        {
            return cachedDays;
        }

        // Not in the cache: ask the real service. A TooManyRequestsException simply passes through to the controller.
        List<Day> days = await _realService.FetchCityHistoricalDataAsync(city, endDate);

        // Only remember real data. An empty list means the fetch failed, and next time we want to try again.
        if (days.Count > 0)
        {
            _cache.Set(key, days, CacheDuration);
        }

        return days;
    }

    /// <summary>
    /// Same place and same end date = same data. The city name isn't part of the key, so e.g. "Aarhus" and
    /// "Aarhus C" share data if they have the same coordinates. Coordinates use a dot whatever the server language.
    /// </summary>
    private static string CacheKey(City city, DateTime endDate)
    {
        string lat = city.Latitude.ToString(CultureInfo.InvariantCulture);
        string lon = city.Longitude.ToString(CultureInfo.InvariantCulture);
        return $"weather:{lat}:{lon}:{endDate:yyyy-MM-dd}";
    }
}
