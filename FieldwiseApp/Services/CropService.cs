using System.Text.Json;
using FieldwiseApp.Models;

namespace FieldwiseApp.Services;

/// <summary>
/// Holds the list of crops. The JSON file is read ONCE, when the service is created at startup,
/// and the crops are then kept in memory for the rest of the app's lifetime.
/// Registered as a singleton in Program.cs, so the whole app shares this one instance.
/// </summary>
public class CropService
{
    private readonly List<Crop> _crops;

    public CropService(string filePath)
    {
        string json = File.ReadAllText(filePath);

        // Deserialize returns null if the file just contains "null", so fall back to an empty list.
        _crops = JsonSerializer.Deserialize<List<Crop>>(json) ?? [];
    }

    /// <summary>All crops, e.g. for the dropdown in the form.</summary>
    public IReadOnlyList<Crop> GetAll() => _crops;

    /// <summary>The crop with this id, or null if there is none.</summary>
    public Crop? GetById(int id) => _crops.FirstOrDefault(crop => crop.Id == id);
}
