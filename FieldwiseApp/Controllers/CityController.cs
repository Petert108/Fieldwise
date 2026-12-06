using FieldwiseApp.Models;
using FieldwiseApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace FieldwiseApp.Controllers;

/// <summary>
/// City lookup for the search box on the front page. Has no page of its own: it only answers
/// the JavaScript in site.js with JSON while the user types.
/// </summary>
/// <param name="citySearchService">Looks up matching cities.</param>
public class CityController(CitySearchService citySearchService) : Controller
{
    private readonly CitySearchService _citySearchService = citySearchService;

    /// <summary>
    /// GET /City/Suggestions?query=aar → a JSON list of cities matching the text typed so far.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Suggestions([FromQuery] string query)
    {
        List<City> suggestions = await _citySearchService.GetCitySuggestionsAsync(query);
        return Json(suggestions);
    }
}
