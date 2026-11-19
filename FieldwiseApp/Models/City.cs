namespace FieldwiseApp.Models;

public class City
{
    public string Name { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? StateOrRegion { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}
