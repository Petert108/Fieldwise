using FieldwiseApp.Models;
using FieldwiseApp.Services;
using FieldwiseApp.Tests.TestHelpers;

namespace FieldwiseApp.Tests.ServiceTests;

[Trait("Level", "Unit")]
public class StatisticsServiceTests
{
    private static readonly Crop Bean = new() { Name = "Bean", KillTemp = -2 };

    [Fact]
    public void CalculateStatistics_DateIsAfterAverageLastKillNight()
    {
        DateTime result = StatisticsService.CalculateStatistics(SyntheticWeather.ColdSprings(), Bean, 0.05, 2027);

        // The mean last kill night is around 15 April, so a 5 % test must land after it
        Assert.True(result > new DateTime(result.Year, 4, 15));
        Assert.True(result < new DateTime(result.Year, 6, 1));
    }

    [Fact]
    public void CreateSowingResult_FillsInEverythingThePageNeeds()
    {
        List<Day> history = SyntheticWeather.ColdSprings();
        City city = new() { Name = "Test City" };

        SowingResult result = StatisticsService.CreateSowingResult(history, city, Bean, 0.05, 2027);

        // Same date as running the test directly
        Assert.Equal(StatisticsService.CalculateStatistics(history, Bean, 0.05, 2027), result.SowingDate);

        // ColdSprings has 50 springs (1975–2024), and every one of them reaches −2 °C
        Assert.Equal(50, result.SpringsOfData);
        Assert.Equal(1975, result.FirstYear);
        Assert.Equal(2024, result.LastYear);
        Assert.Equal(50, result.LastKillNightPerSpring.Count);

        // All last kill nights are between 5 and 25 April, so the median must be too
        Assert.InRange(result.MedianLastKillNight, new DateTime(2027, 4, 5), new DateTime(2027, 4, 25));

        // Passed through unchanged
        Assert.Same(city, result.City);
        Assert.Same(Bean, result.Crop);
    }

    [Fact]
    public void CreateSowingResult_ThrowsWhenCropHasNoKillTemp()
    {
        Crop noKillTemp = new() { Name = "Mystery", KillTemp = null };
        City city = new() { Name = "Test City" };

        Assert.Throws<ArgumentException>(() =>
            StatisticsService.CreateSowingResult(SyntheticWeather.ColdSprings(), city, noKillTemp, 0.05, 2027));
    }

    [Fact]
    public void CalculateStatistics_SmallerAlphaGivesLaterDate()
    {
        List<Day> history = SyntheticWeather.ColdSprings();

        DateTime at10 = StatisticsService.CalculateStatistics(history, Bean, 0.10, 2027);
        DateTime at05 = StatisticsService.CalculateStatistics(history, Bean, 0.05, 2027);
        DateTime at01 = StatisticsService.CalculateStatistics(history, Bean, 0.01, 2027);

        Assert.True(at10 < at05);
        Assert.True(at05 < at01);
    }

    [Fact]
    public void CalculateStatistics_AlphaHalfGivesTheMean()
    {
        // With alpha = 0.5 the t-value is 0, so the date is the mean last kill night rounded up
        double mean = Enumerable.Range(1975, 50).Average(year => 105 + ((year % 11) - 5) * 2.0);  // 105.4
        int expectedDay = (int)Math.Ceiling(mean);                                                 // 106 = 16 April

        DateTime result = StatisticsService.CalculateStatistics(SyntheticWeather.ColdSprings(), Bean, 0.5, 2027);

        Assert.Equal(new DateTime(2027, 1, 1).AddDays(expectedDay - 1), result);
    }

    [Theory]
    [InlineData(2027)]  // normal year
    [InlineData(2028)]  // leap year: must still land on the same calendar date
    public void CalculateStatistics_UsesGivenYear(int year)
    {
        DateTime result = StatisticsService.CalculateStatistics(SyntheticWeather.ColdSprings(), Bean, 0.5, year);

        Assert.Equal(new DateTime(year, 4, 16), result);
    }

    [Fact]
    public void CalculateStatistics_ThrowsWhenCropHasNoKillTemp()
    {
        Crop noTemp = new() { Name = "Unknown", KillTemp = null };
        Assert.Throws<ArgumentException>(() => StatisticsService.CalculateStatistics(SyntheticWeather.ColdSprings(), noTemp, 0.05, 2027));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]   // percent instead of a fraction
    public void CalculateStatistics_ThrowsOnInvalidAlpha(double alpha)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StatisticsService.CalculateStatistics(SyntheticWeather.ColdSprings(), Bean, alpha, 2027));
    }

    [Fact]
    public void CalculateStatistics_ThrowsWhenKillTempNeverReached()
    {
        Crop hardy = new() { Name = "Hardy", KillTemp = -30 };
        Assert.Throws<InvalidOperationException>(() => StatisticsService.CalculateStatistics(SyntheticWeather.ColdSprings(), hardy, 0.05, 2027));
    }

    [Theory]
    [InlineData(2026, 1, 1, 2026)]    // start of the year → this spring
    [InlineData(2026, 6, 30, 2026)]   // last day of spring → still this spring
    [InlineData(2026, 7, 1, 2027)]    // first day after spring → next spring
    [InlineData(2026, 11, 24, 2027)]  // autumn → next spring
    public void NextSpringYear_SwitchesToNextYearAfter30June(int year, int month, int day, int expected)
    {
        DateTime today = new(year, month, day);
        Assert.Equal(expected, StatisticsService.NextSpringYear(today));
    }

    [Theory]
    [InlineData(2026, 11, 25, 2026)] // autumn: last spring was this year
    [InlineData(2027, 4, 15, 2026)]  // spring 2027 is still going on, so use 2026
    [InlineData(2027, 6, 30, 2026)]  // 30 June itself isn't over yet
    [InlineData(2027, 7, 1, 2027)]   // from 1 July, spring 2027 is complete
    public void LastFinishedSpringEnd_IsThe30JuneOfTheLastCompleteSpring(int year, int month, int day, int expectedYear)
    {
        DateTime today = new(year, month, day);
        Assert.Equal(new DateTime(expectedYear, 6, 30), StatisticsService.LastFinishedSpringEnd(today));
    }

    [Fact]
    public void HasEnoughColdSprings_TrueWhenSpringsReachKillTemp()
    {
        Assert.True(StatisticsService.HasEnoughColdSprings(SyntheticWeather.ColdSprings(), Bean));
    }

    [Fact]
    public void HasEnoughColdSprings_FalseWhenKillTempNeverReached()
    {
        Crop hardy = new() { Name = "Hardy", KillTemp = -30 };
        Assert.False(StatisticsService.HasEnoughColdSprings(SyntheticWeather.ColdSprings(), hardy));
    }

    [Fact]
    public void HasEnoughColdSprings_FalseWhenNoData()
    {
        Assert.False(StatisticsService.HasEnoughColdSprings([], Bean));
    }

    // ---------- Boundary: MinColdSeasons = 3 ----------

    [Theory]
    [InlineData(2, false)]   // just below the minimum
    [InlineData(3, true)]    // exactly the minimum
    [InlineData(4, true)]    // just above the minimum
    public void HasEnoughColdSprings_NeedsAtLeastThreeColdSprings(int coldYears, bool expected)
    {
        Assert.Equal(expected, StatisticsService.HasEnoughColdSprings(SyntheticWeather.OnlySomeSpringsFreeze(coldYears), Bean));
    }

    [Fact]
    public void CalculateStatistics_ExactlyThreeColdSprings_GivesADate()
    {
        DateTime result = StatisticsService.CalculateStatistics(SyntheticWeather.OnlySomeSpringsFreeze(3), Bean, 0.05, 2027);

        Assert.Equal(2027, result.Year);
    }

    [Fact]
    public void CalculateStatistics_TwoColdSprings_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            StatisticsService.CalculateStatistics(SyntheticWeather.OnlySomeSpringsFreeze(2), Bean, 0.05, 2027));
    }

    // ---------- Boundary: alpha just inside (0, 1) ----------

    [Theory]
    [InlineData(0.01)]   // smallest risk the app allows (1 %)
    [InlineData(0.20)]   // largest risk the app allows (20 %)
    [InlineData(0.99)]   // just below 1
    public void CalculateStatistics_AlphaInsideRange_GivesADate(double alpha)
    {
        DateTime result = StatisticsService.CalculateStatistics(SyntheticWeather.ColdSprings(), Bean, alpha, 2027);

        Assert.Equal(2027, result.Year);
    }
}
