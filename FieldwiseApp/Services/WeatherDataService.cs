using System.Globalization;
using FieldwiseApp.Models;

namespace FieldwiseApp.Services;

/// <summary>
/// Fetches a city's historical daily minimum temperatures (1945 onwards) from the Open-Meteo archive API
/// and returns them as a list of Days. This is the raw data the StatisticsService runs its test on.
/// </summary>
public class WeatherDataService(HttpClient httpClient){
    private readonly HttpClient _httpClient = httpClient;

    public async Task<List<Day>> FetchCityHistoricalDataAsync(City city)
    {
        try
        {
            var json = await _httpClient.GetStringAsync(UrlBuilder(city));
            List<Day> listOfDays = ApiResponseParserService.ParseHistoricalData(json);
            return listOfDays;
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

    private static string UrlBuilder(City suggestion)
    {
        try
        {
            if (suggestion == null)
            {
            throw new ArgumentNullException(nameof(suggestion), "City suggestion cannot be null.");
            }

            string lat = suggestion.Latitude.ToString(CultureInfo.InvariantCulture);
            string lon = suggestion.Longitude.ToString(CultureInfo.InvariantCulture);
            string url = $"https://archive-api.open-meteo.com/v1/archive?latitude={Uri.EscapeDataString(lat)}&longitude={Uri.EscapeDataString(lon)}&daily=temperature_2m_min&start_date=1945-01-01&end_date=2026-06-30&format=json&timezone=auto";
            return url;
        }

        catch (ArgumentNullException ex)
        {
            Console.WriteLine($"Argument null error: {ex.Message}");
            return string.Empty;
        }
    }
}


