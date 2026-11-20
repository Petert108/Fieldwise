using System.Text.Json;
using FieldwiseApp.Models;

namespace FieldwiseApp.Services;

public static class ApiResponseParserService
{

    public static List<Day> ParseHistoricalData(string jsonString)
    {
        try
        {
        JsonDocument jsonDocument = JsonDocument.Parse(jsonString);
        JsonElement dailyElement = jsonDocument.RootElement.GetProperty("daily");
        JsonElement datesElement = dailyElement.GetProperty("time");
        JsonElement temperaturesElement = dailyElement.GetProperty("temperature_2m_min");
        List<Day> days = [];

        for (int index = 0; index < datesElement.GetArrayLength(); index++)
        {
            days.Add(new Day
            {
                Date = datesElement[index].GetDateTime(),
                TempMin = temperaturesElement[index].GetDouble()
            });
        }

        return days;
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