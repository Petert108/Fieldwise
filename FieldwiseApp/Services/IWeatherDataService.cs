using FieldwiseApp.Models;

namespace FieldwiseApp.Services;

/// <summary>
/// Anything that can give us a city's historical daily minimum temperatures.
/// Implemented by WeatherDataService (asks Open-Meteo) and by CachingWeatherDataService (the proxy that
/// remembers earlier answers). The controller only knows this interface, so it doesn't care which one it gets.
/// </summary>
public interface IWeatherDataService
{
    /// <returns>The days from 1945 to endDate, or an empty list if the data couldn't be fetched.</returns>
    /// <exception cref="TooManyRequestsException">Open-Meteo answered 429 (we asked too much too quickly).</exception>
    Task<List<Day>> FetchCityHistoricalDataAsync(City city, DateTime endDate);
}
