using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FieldwiseApp.Models;

public class City
{
    public string Name { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? StateOrRegion { get; set; }

    // The coordinates come from the URL, which can be edited by hand.
    // [BindRequired]: the value must be in the request. [Required] wouldn't work here, because a double always
    // has a value (0.0), so a missing coordinate would silently become 0.0 and point to the wrong place.
    // [Range]: the only possible coordinates on Earth.
    [BindRequired, Range(-90.0, 90.0)]
    public double Latitude { get; set; }

    [BindRequired, Range(-180.0, 180.0)]
    public double Longitude { get; set; }
}
