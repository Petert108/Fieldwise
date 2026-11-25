using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using FieldwiseApp.Models;
using FieldwiseApp.Services;

namespace FieldwiseApp.Controllers;

/// <summary>
/// Serves the general pages: the start page with the city search and crop dropdown, the privacy page,
/// and the error page shown when something crashes.
/// </summary>
/// <param name="cropService">Provides the list of crops for the dropdown on the start page.</param>
public class HomeController(CropService cropService) : Controller
{
    private readonly CropService _cropService = cropService;

    public IActionResult Index()
    {
        // The crop list is the view's model, so the dropdown can loop over it.
        return View(_cropService.GetAll());
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
