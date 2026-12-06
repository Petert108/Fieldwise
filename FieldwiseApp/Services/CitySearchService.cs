using System.Text.Json;
using FieldwiseApp.Models;

namespace FieldwiseApp.Services;

/// <summary>
/// Turns what the user types in the city search box into up to 5 matching cities
/// (name, country, region and coordinates) using the Open-Meteo geocoding API.
/// The chosen city's coordinates are what we later fetch weather history for.
/// </summary>
public class CitySearchService(HttpClient httpClient)
{
    private readonly HttpClient _httpClient = httpClient;

    public async Task<List<City>> GetCitySuggestionsAsync(string query)
        {
        
        try{
            
            // API URL FOR GETTING NAME, COUNTRY, STATEO OR REGION, LAT AND LONG FOR FIRST 5 SUGGESTIONS
            string urlForRecommendations =
            $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(query)}&count=5&language=en&format=json";
            
            // RESPONSE AS JSON-STRING
            string jsonString = await _httpClient.GetStringAsync(urlForRecommendations);

            // INSTANTIATE JSON-DOCUMENT FROM JSON-STRING
            JsonDocument doc = JsonDocument.Parse(jsonString);

            // CHECK IF RESPONSE CONTAINS RESULTS, ELSE RETURN EMPTY ARRAY TO PREVENT CRASH
            if(!doc.RootElement.TryGetProperty("results", out JsonElement results))
            {
                throw new JsonException("No results found in the API response.");
            }

            // INSTANTIATE CITY-SUGGESTION FOR THE SEARCH FUNCTION
            List<City> suggestions = [];
            foreach (JsonElement result in results.EnumerateArray())
            {

                // City might not have one
                string stateOrRegion = "";
                if (result.TryGetProperty("admin1", out JsonElement admin1) && admin1.ValueKind == JsonValueKind.String)
                {
                    stateOrRegion = admin1.GetString() ?? "";
                }

                suggestions.Add(new City
                {
                    Name = result.GetProperty("name").GetString() ?? "Could not fetch city name",
                    Country = result.GetProperty("country").GetString() ?? "Could not fetch city country",
                    StateOrRegion = stateOrRegion,
                    Latitude = result.GetProperty("latitude").GetDouble(),
                    Longitude = result.GetProperty("longitude").GetDouble()
                });
            }
            return suggestions;
        }
        catch (HttpRequestException ex)
            {
                // Handle HTTP request errors
                Console.WriteLine($"HTTP request error: {ex.Message}");
                return [];
            }
            catch (JsonException ex)
            {
                // Handle JSON parsing errors
                Console.WriteLine($"JSON parsing error: {ex.Message}");
                return [];
            }
            catch (Exception ex)
            {
                // Handle other exceptions
                Console.WriteLine($"An error occurred: {ex.Message}");
                return [];
            }
    }
}
