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
    /// <returns>The Results page, or a redirect to the front page with an error message if the input is invalid
    /// or the date can't be calculated.</returns>
    [HttpGet]
    public async Task<IActionResult> Results([FromQuery(Name = "city")] City city, [FromQuery] int cropId, [FromQuery] int risk = StatisticsService.DefaultRiskPercent)
    {
        // The three checks below only fail if the URL was edited by hand. Instead of a bare 400 text page
        // (no layout, no way back), the user is sent to the front page with the message in the red error box.
        Crop? crop = _cropRepository.GetById(cropId);
        if (crop == null)
        {
            TempData["SearchError"] = $"Unknown crop id {cropId}. Please pick a crop from the list.";
            return RedirectToAction("Index", "Home");
        }

        // The form in the html itself blocks invalid values, but the URL can be edited by hand (e.g. ?risk=500 or ?risk=3,5).
        // Checked before fetching the weather, so a bad request doesn't cost an API call.
        // A value that isn't an int would otherwise silently fall back to the default 5 %.
        bool riskUnreadable = ModelState.GetValidationState("risk") == ModelValidationState.Invalid;
        if (riskUnreadable || risk is < StatisticsService.MinRiskPercent or > StatisticsService.MaxRiskPercent)
        {
            TempData["SearchError"] = $"Risk must be a whole number from {StatisticsService.MinRiskPercent} to {StatisticsService.MaxRiskPercent} %.";
            return RedirectToAction("Index", "Home");
        }

        // Same idea for the city: site.js only sends the form when a city is chosen, but the URL can be edited by hand.
        // [BindRequired] and [Range] on City mark a missing or impossible coordinate as invalid; without this check
        // a missing coordinate would become 0.0 and we would calculate a date for the wrong place.
        // Only the coordinates are checked, not ModelState.IsValid, so e.g. an empty country is still allowed.
        // [FromQuery(Name = "city")] keeps the keys "city.Latitude"/"city.Longitude" even if the URL has no city fields at all
        // (without it, ASP.NET would then try to bind without the "city." prefix and this check would miss it).
        bool coordinatesInvalid = ModelState.GetValidationState("city.Latitude") == ModelValidationState.Invalid
                                  || ModelState.GetValidationState("city.Longitude") == ModelValidationState.Invalid;
        if (coordinatesInvalid)
        {
            TempData["SearchError"] = "The city must have a latitude from -90 to 90 and a longitude from -180 to 180. " +
                                      "Please search for the city again.";
            return RedirectToAction("Index", "Home");
        }

        // Only fetch complete springs (see LastFinishedSpringEnd for why)
        DateTime endDate = StatisticsService.LastFinishedSpringEnd(DateTime.Today);
        List<Day> days;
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

        double alpha = risk / 100.0; // 100.0 to avoid integer division
        int year = StatisticsService.NextSpringYear(DateTime.Today);
        SowingResult result = StatisticsService.CreateSowingResult(days, city, crop, alpha, year);

        // The results page needs to know every crop, so the user can change it without going back to the front page.
        ViewData["Crops"] = _cropRepository.GetAll();
        return View(result); // finds Views/Sowing/Results.cshtml because this controller is called Sowing and the action we want is called Results
    }
}