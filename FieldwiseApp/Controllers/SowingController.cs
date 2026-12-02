using FieldwiseApp.Models;
using FieldwiseApp.Repositories;
using FieldwiseApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FieldwiseApp.Controllers;

/// <summary>
/// Handles the sowing feature: when the form is submitted, fetches the city's weather history,
/// runs the statistics test for the chosen crop and shows the result page.
/// </summary>
/// <param name="weatherDataService">Fetches the chosen city's historical temperatures. Only the interface is known here:
/// Program.cs hands us the caching proxy (CachingWeatherDataService) with the real service inside it.</param>
/// <param name="cropRepository">Finds the chosen crop (and its kill temperature) by id.</param>
public class SowingController(IWeatherDataService weatherDataService, CropRepository cropRepository) : Controller
{
    private readonly IWeatherDataService _weatherDataService = weatherDataService;
    private readonly CropRepository _cropRepository = cropRepository;

    /// <summary>
    /// Finds the earliest safe sowing date for the chosen crop in the chosen city: gets the crop,
    /// fetches the city's weather history, runs the one-sided test and shows the Results page.
    /// Sends the user back to the front page with a message if the date can't be calculated.
    /// </summary>
    /// <param name="city">The city picked in the search box (name, country and coordinates).</param>
    /// <param name="cropId">Id of the crop picked on the front page.</param>
    /// <param name="risk">Accepted risk of a killing night after the date, in whole percent (5 = alpha 0.05). Defaults to 5 if left out.</param>
    /// <returns>The Results page. For an unknown crop, a redirect to the front page with an error message, or BadRequest.</returns>
    [HttpGet]
    public async Task<IActionResult> Results([FromQuery] City city, [FromQuery] int cropId, [FromQuery] int risk = StatisticsService.DefaultRiskPercent)
    {
        Crop? crop = _cropRepository.GetById(cropId);
        if (crop == null)
            return BadRequest($"Unknown crop id {cropId}.");

        // The form already blocks values outside the range, but anyone can type e.g. ?risk=500 in the address bar.
        // Checked BEFORE fetching the weather, so a bad request doesn't cost an API call.
        // ModelState: if the text can't be read as an int (e.g. "3,5" or "abc"), model binding gives up, marks "risk" as
        // invalid and leaves the default value (5). Without this check the user would silently get 5 %.
        bool riskUnreadable = ModelState.GetValidationState("risk") == ModelValidationState.Invalid;
        if (riskUnreadable || risk is < StatisticsService.MinRiskPercent or > StatisticsService.MaxRiskPercent)
            return BadRequest($"Risk must be a whole number from {StatisticsService.MinRiskPercent} to {StatisticsService.MaxRiskPercent} %.");

        // Only fetch complete springs (see LastFinishedSpringEnd for why)
        DateTime endDate = StatisticsService.LastFinishedSpringEnd(DateTime.Today);
        List<Day> days; // declared outside try, so it still exists after the try block
        try
        {
            days = await _weatherDataService.FetchCityHistoricalDataAsync(city, endDate);
        }
        catch (TooManyRequestsException)
        {
            // Open-Meteo's free plan limits how many requests may run at the same time (its 429 says "Too many concurrent
            // requests"), and each of our requests is large (80 years of data), so a few at once can be enough.
            TempData["SearchError"] = "The free weather service we use (Open-Meteo) is getting too many requests right now. " +
                                      "Please wait a minute and try again.";
            return RedirectToAction("Index", "Home");
        }

        // An empty list means the weather API failed for another reason (e.g. no internet),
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

        double alpha = risk / 100.0; // 100.0, not 100: 5 / 100 would be integer division and give 0
        int year = StatisticsService.NextSpringYear(DateTime.Today); // TODO: let the user choose the year in the form
        SowingResult result = StatisticsService.CreateSowingResult(days, city, crop, alpha, year);
        return View(result); // finds Views/Sowing/Results.cshtml because the action is called Results
    }
}