namespace FieldwiseApp.Models;

public class Crop
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public double MinGerminationSoilTempC { get; set; }
    public double SowingSoilTempC { get; set; }
    public double? KillTemp { get; set; }
    
}