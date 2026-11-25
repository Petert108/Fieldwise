using FieldwiseApp.Models;
using FieldwiseApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace FieldwiseApp.Controllers;

/// <summary>
/// Handles the sowing feature: serves city suggestions to the search box as JSON, and when the form is submitted
/// fetches the city's weather history, runs the statistics test for the chosen crop and shows the result page.
/// </summary>
/// <param name="citySearchService">Looks up matching cities for the search box.</param>
/// <param name="weatherDataService">Fetches the chosen city's historical temperatures.</param>
/// <param name="cropService">Finds the chosen crop (and its kill temperature) by id.</param>
public class SowingController(CitySearchService citySearchService, WeatherDataService weatherDataService, CropService cropService) : Controller
{
    private readonly CitySearchService _citySearchService = citySearchService;
    private readonly WeatherDataService _weatherDataService = weatherDataService;
    private readonly CropService _cropService = cropService;


    [HttpGet]
    public async Task<IActionResult> CitySuggestions([FromQuery] string query)
    {
        List<City> suggestions = await _citySearchService.GetCitySuggestionsAsync(query);
        return Json(suggestions);
    }

    // GET because this only reads data and calculates, nothing is saved. The whole question
    // (city + crop) is in the URL, so the result page can be reloaded or bookmarked.
    [HttpGet]
    public async Task<IActionResult> FetchHistoricalData([FromQuery] City city, [FromQuery] int cropId)
    {
        Crop? crop = _cropService.GetById(cropId);
        if (crop == null)
            return BadRequest($"Unknown crop id {cropId}.");

        List<Day> days = await _weatherDataService.FetchCityHistoricalDataAsync(city);

        // An empty list means the weather API failed (e.g. no internet or too many requests),
        // NOT that the city is warm, so it gets its own message.
        if (days.Count == 0)
        {
            // TempData => dictionary, square brackets look up / set value by key, here: the key is SearchError and value is the message
            TempData["SearchError"] = $"Could not fetch weather data for {city.Name}. Please try again in a minute.";
            return RedirectToAction("Index", "Home");
        }

        if (!StatisticsService.HasEnoughColdSprings(days, crop))
        {
            TempData["SearchError"] = $"The temperature in {city.Name} rarely drops to {crop.KillTemp} °C in spring, " +
                                      $"so there's not enough data to calculate a safe sowing date for {crop.Name}.";
            return RedirectToAction("Index", "Home");
        }

        double alpha = 0.05; // TODO: let the user choose the confidence
        int year = StatisticsService.NextSpringYear(DateTime.Today); // TODO: let the user choose the year in the form
        DateTime sowingDate = StatisticsService.CalculateStatistics(days, crop, alpha, year);
        return View("Results", sowingDate);
    }
}