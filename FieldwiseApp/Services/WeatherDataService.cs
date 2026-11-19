using System.Globalization;
using FieldwiseApp.Models;

namespace FieldwiseApp.Services;

public class WeatherDataService(HttpClient httpClient)
{
    private readonly HttpClient _httpClient = httpClient;

    public async Task<List<Day>> FetchCityHistoricalDataAsync(City city)
    {
        var json = await _httpClient.GetStringAsync(UrlBuilder(city));
        List<Day> listOfDays = ApiResponseParser.ParseHistoricalData(json);
        return listOfDays;
    } 

    private static string UrlBuilder(City suggestion)
    {
        string lat = suggestion.Latitude.ToString(CultureInfo.InvariantCulture);
        string lon = suggestion.Longitude.ToString(CultureInfo.InvariantCulture);
        
        string url = $"https://archive-api.open-meteo.com/v1/archive?latitude={Uri.EscapeDataString(lat)}&longitude={Uri.EscapeDataString(lon)}&daily=temperature_2m_min&start_date=1945-01-01&end_date=2026-06-30&format=json&timezone=auto";
        return url;
    }
}




