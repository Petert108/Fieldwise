using FieldwiseApp.Models;
using FieldwiseApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace FieldwiseApp.Controllers;

public class SowingController(CitySearchService citySearchService, WeatherDataService weatherDataService, StatisticsService statisticsService) : Controller
{
    private readonly CitySearchService _citySearchService = citySearchService;
    private readonly WeatherDataService _weatherDataService = weatherDataService;
    private readonly StatisticsService _statisticsService = statisticsService;

    [HttpGet]
    public Task<IActionResult> CitySuggestions([FromQuery] string query)
    {
        // TODO: Validate the query, fetch suggestions, and return them as JSON.
        throw new NotImplementedException();
    }

    [HttpPost]
    public Task<IActionResult> Estimate([FromForm] City city, [FromForm] int cropId, [FromForm] double alpha)
    {
        // TODO: Fetch historical weather and crop data, calculate the estimate, and return the result.
        throw new NotImplementedException();
    }
}