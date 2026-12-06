using System.Globalization;
using System.Net;
using FieldwiseApp.Models;

namespace FieldwiseApp.Services;

/// <summary>
/// Fetches a city's historical daily minimum temperatures (1945 onwards) from the Open-Meteo archive API
/// and returns them as a list of Days. This is the raw data the StatisticsService runs its test on.
/// </summary>
public class WeatherDataService(HttpClient httpClient) : IWeatherDataService {
    private readonly HttpClient _httpClient = httpClient;

    /// <param name="city">The city whose weather history we want.</param>
    /// <param name="endDate">The last day to fetch. The caller decides this (see StatisticsService.LastFinishedSpringEnd),
    /// so this class only fetches and doesn't need to know what a spring is.</param>
    public async Task<List<Day>> FetchCityHistoricalDataAsync(City city, DateTime endDate)
    {
        try
        {
            var json = await _httpClient.GetStringAsync(UrlBuilder(city, endDate));
            List<Day> listOfDays = ApiResponseParserService.ParseHistoricalData(json);
            return listOfDays;
        }
        // "when" = an exception filter: this catch only runs if the condition is true, otherwise the next catch is tried.
        // A 429 is passed on as its own exception, so the controller can tell the user to wait.
        // (An exception thrown inside a catch block is NOT caught by the other catch blocks below.)
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            throw new TooManyRequestsException("Open-Meteo answered 429 Too Many Requests.", ex);
        }
        catch (HttpRequestException ex)
        {
            // Handle HTTP request errors
            Console.WriteLine($"HTTP request error: {ex.Message}");
            return [];
        }
        catch (Exception ex)
        {
            // Handle other exceptions
            Console.WriteLine($"An error occurred: {ex.Message}");
            return [];
        }
    } 

    private static string UrlBuilder(City suggestion, DateTime endDate)
    {
        try
        {
            if (suggestion == null)
            {
            throw new ArgumentNullException(nameof(suggestion), "City suggestion cannot be null.");
            }

            string lat = suggestion.Latitude.ToString(CultureInfo.InvariantCulture);
            string lon = suggestion.Longitude.ToString(CultureInfo.InvariantCulture);
            string end = endDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); // the format the API expects
            string url = $"https://archive-api.open-meteo.com/v1/archive?latitude={Uri.EscapeDataString(lat)}&longitude={Uri.EscapeDataString(lon)}&daily=temperature_2m_min&start_date=1945-01-01&end_date={end}&format=json&timezone=auto";
            return url;
        }

        catch (ArgumentNullException ex)
        {
            Console.WriteLine($"Argument null error: {ex.Message}");
            return string.Empty;
        }
    }
}


