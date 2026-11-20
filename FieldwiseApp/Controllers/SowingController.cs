using FieldwiseApp.Models;
using FieldwiseApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace FieldwiseApp.Controllers;

public class SowingController(CitySearchService citySearchService, WeatherDataService weatherDataService) : Controller
{
    private readonly CitySearchService _citySearchService = citySearchService;
    private readonly WeatherDataService _weatherDataService = weatherDataService;


    [HttpGet]
    public async Task<IActionResult> CitySuggestions([FromQuery] string query)
    {
        List<City> suggestions = await _citySearchService.GetCitySuggestionsAsync(query);
        return Json(suggestions);
    }

    [HttpPost]
    public async Task<IActionResult> FetchHistoricalData([FromForm] City city)
    {
        List<Day> days = await _weatherDataService.FetchCityHistoricalDataAsync(city);
        Crop crop = new();
        int alpha = 5;
        DateTime sowingDate = StatisticsService.CalculateStatistics(days, crop, alpha);
        return View("Results", sowingDate);
    }
}