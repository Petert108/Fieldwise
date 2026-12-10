using FieldwiseApp.Models;

namespace FieldwiseApp.Tests.UnitTests;

/// <summary>
/// Unit tests for the three values SowingResult calculates itself (the "=>" properties).
/// The other properties are only stored, so there is nothing to test there.
/// </summary>
[Trait("Level", "Unit")]
public class SowingResultTests
{
    private static readonly DateTime April15 = new(2027, 4, 15);   // DayIndex 105

    // A result where only the values these tests care about matter; the rest is just filled in.
    private static SowingResult CreateResult(DateTime sowingDate, List<int> lastKillNights, double alpha = 0.05) => new()
    {
        City = new City { Name = "Test City" },
        Crop = new Crop { Name = "Bean", KillTemp = -2 },
        SowingDate = sowingDate,
        Alpha = alpha,
        LastKillNightPerSpring = lastKillNights,
        SpringsOfData = lastKillNights.Count,
        FirstYear = 2000,
        LastYear = 2024,
        MedianLastKillNight = sowingDate
    };

    // ---------- SpringsWithKillNightAfterSowing (ZOMBIES: Zero, One, Many, Boundary) ----------

    [Fact]
    public void SpringsWithKillNightAfterSowing_NoSprings_IsZero()
    {
        SowingResult result = CreateResult(April15, []);

        Assert.Equal(0, result.SpringsWithKillNightAfterSowing);
    }

    [Fact]
    public void SpringsWithKillNightAfterSowing_OneSpringAfter_IsOne()
    {
        SowingResult result = CreateResult(April15, [120]);

        Assert.Equal(1, result.SpringsWithKillNightAfterSowing);
    }

    [Fact]
    public void SpringsWithKillNightAfterSowing_ManySprings_CountsOnlyThoseAfter()
    {
        // 90 and 100 are before 15 April (105); 110, 120 and 130 are after it
        SowingResult result = CreateResult(April15, [90, 100, 110, 120, 130]);

        Assert.Equal(3, result.SpringsWithKillNightAfterSowing);
    }

    [Fact]
    public void SpringsWithKillNightAfterSowing_NightOnTheSowingDayItself_IsCounted()
    {
        // Boundary: a kill night ON the sowing day would still kill the crop, so it counts
        SowingResult result = CreateResult(April15, [105]);

        Assert.Equal(1, result.SpringsWithKillNightAfterSowing);
    }

    [Fact]
    public void SpringsWithKillNightAfterSowing_NightTheDayBefore_IsNotCounted()
    {
        // Boundary: the day before the sowing day (104) is safe
        SowingResult result = CreateResult(April15, [104]);

        Assert.Equal(0, result.SpringsWithKillNightAfterSowing);
    }

    // ---------- RiskPercent ----------

    [Theory]
    [InlineData(0.01, 1)]    // smallest risk the user can choose
    [InlineData(0.05, 5)]    // the default
    [InlineData(0.20, 20)]   // largest risk the user can choose
    public void RiskPercent_IsAlphaAsWholePercent(double alpha, int expectedPercent)
    {
        SowingResult result = CreateResult(April15, [100], alpha);

        Assert.Equal(expectedPercent, result.RiskPercent);
    }

    [Fact]
    public void RiskPercent_RoundsInsteadOfCuttingOff()
    {
        // 0.29 * 100 = 28.999999999999996 in floating point: a plain (int) cast would give 28
        SowingResult result = CreateResult(April15, [100], alpha: 0.29);

        Assert.Equal(29, result.RiskPercent);
    }

    // ---------- SowingDayIndex ----------

    [Theory]
    [InlineData(2027)]   // normal year
    [InlineData(2028)]   // leap year: 29 February must not push 15 April one day later
    public void SowingDayIndex_SameCalendarDate_GivesSameNumberEveryYear(int year)
    {
        SowingResult result = CreateResult(new DateTime(year, 4, 15), [100]);

        Assert.Equal(105, result.SowingDayIndex);
    }
}
