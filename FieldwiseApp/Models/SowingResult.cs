namespace FieldwiseApp.Models;

/// <summary>
/// The result of one sowing calculation: everything the Results page shows. A plain data class
/// that StatisticsService.CreateSowingResult fills in and the controller passes to the view, so the view doesn't have to calculate anything itself.
/// </summary>
public class SowingResult
{
    public required City City { get; set; }
    public required Crop Crop { get; set; }

    /// <summary>The earliest safe sowing date found by the one-sided test.</summary>
    public required DateTime SowingDate { get; set; }
    public required double Alpha { get; set; }

    /// <summary>The last kill night (DayIndex) of every spring that reached the kill temperature.</summary>
    public required List<int> LastKillNightPerSpring { get; set; }

    /// <summary>How many springs of weather data we had in total (also those without a cold night).</summary>
    public required int SpringsOfData { get; set; }
    public required int FirstYear { get; set; }
    public required int LastYear { get; set; }

    /// <summary>The middle value of LastKillNightPerSpring, as a date: the median last kill night.</summary>
    public required DateTime MedianLastKillNight { get; set; }

    // Calculated from the values above, not stored.
    public int SowingDayIndex => Services.StatisticsService.DayIndex(SowingDate);
    // Alpha as whole percent (0.05 → 5), for the risk picker. Round first: e.g. 0.29 * 100 is 28.9999… in floating point.
    public int RiskPercent => (int)Math.Round(Alpha * 100);

    /// <summary>How many past springs still had a kill night on or after the sowing date.</summary>
    public int SpringsWithKillNightAfterSowing => LastKillNightPerSpring.Count(day => day >= SowingDayIndex);
}
