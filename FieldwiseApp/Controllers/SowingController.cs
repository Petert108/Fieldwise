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
        double alpha = 0.05; // TODO: let the user choose the confidence
        int year = DateTime.Today.Year; // TODO: let the user choose the year in the form
        DateTime sowingDate = StatisticsService.CalculateStatistics(days, crop, alpha, year);
        return View("Results", sowingDate);
    }
}