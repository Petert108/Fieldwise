using FieldwiseApp.Models;
using FieldwiseApp.Repositories;
using FieldwiseApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace FieldwiseApp.Controllers;

/// <summary>
/// Handles the sowing feature: serves city suggestions to the search box as JSON, and when the form is submitted
/// fetches the city's weather history, runs the statistics test for the chosen crop and shows the result page.
/// </summary>
/// <param name="citySearchService">Looks up matching cities for the search box.</param>
/// <param name="weatherDataService">Fetches the chosen city's historical temperatures.</param>
/// <param name="cropRepository">Finds the chosen crop (and its kill temperature) by id.</param>
public class SowingController(CitySearchService citySearchService, WeatherDataService weatherDataService, CropRepository cropRepository) : Controller
{
    private readonly CitySearchService _citySearchService = citySearchService;
    private readonly WeatherDataService _weatherDataService = weatherDataService;
    private readonly CropRepository _cropRepository = cropRepository;


    [HttpGet]
    public async Task<IActionResult> CitySuggestions([FromQuery] string query)
    {
        List<City> suggestions = await _citySearchService.GetCitySuggestionsAsync(query);
        return Json(suggestions);
    }

    /// <summary>
    /// Finds the earliest safe sowing date for the chosen crop in the chosen city: gets the crop,
    /// fetches the city's weather history, runs the one-sided test and shows the Results page.
    /// Sends the user back to the front page with a message if the date can't be calculated.
    /// </summary>
    /// <param name="city">The city picked in the search box (name, country and coordinates).</param>
    /// <param name="cropId">Id of the crop picked on the front page.</param>
    /// <returns>The Results page, a redirect to the front page with an error message, or BadRequest for an unknown crop.</returns>
    [HttpGet]
    public async Task<IActionResult> Results([FromQuery] City city, [FromQuery] int cropId)
    {
        Crop? crop = _cropRepository.GetById(cropId);
        if (crop == null)
            return BadRequest($"Unknown crop id {cropId}.");

        // Only fetch complete springs (see LastFinishedSpringEnd for why)
        DateTime endDate = StatisticsService.LastFinishedSpringEnd(DateTime.Today);
        List<Day> days = await _weatherDataService.FetchCityHistoricalDataAsync(city, endDate);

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

        // Extra numbers for the result page (the chart and the info cards)
        List<int> lastKillNightPerSpring = StatisticsService.LastKillNightPerSpring(days, crop);
        List<int> sorted = lastKillNightPerSpring.Order().ToList();
        int medianDay = sorted[sorted.Count / 2];

        var result = new SowingResult
        {
            City = city,
            Crop = crop,
            SowingDate = sowingDate,
            Alpha = alpha,
            LastKillNightPerSpring = lastKillNightPerSpring,
            SpringsOfData = days.Select(day => day.Date.Year).Distinct().Count(),
            FirstYear = days.Min(day => day.Date.Year),
            LastYear = days.Max(day => day.Date.Year),
            MedianLastFrost = StatisticsService.ToDate(year, medianDay)
        };
        return View(result); // finds Views/Sowing/Results.cshtml because the action is called Results
    }
}