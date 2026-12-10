using FieldwiseApp.Models;
using MathNet.Numerics.Distributions;

namespace FieldwiseApp.Services;

/// <summary>
/// Calculates the earliest safe sowing date for a crop: the day after which, with a chosen confidence (1 − alpha),
/// there will be no more nights cold enough to kill it. Uses a one-sided t-test on a city's historical spring temperatures.
/// </summary>
/// <remarks>
/// HOW THE ONE-SIDED TEST WORKS
///
/// 1. For every past spring (1 Jan – 30 Jun), find X = the LAST day with TempMin ≤ crop.KillTemp
///    (the last night cold enough to kill the crop).
/// 2. Compute x̄ (mean) and s (sample standard deviation) of the n values, and assume X ~ Normal.
///    The last kill night in a future spring then follows
///        T = (X_new − x̄) / (s · √(1 + 1/n))  ~  t(n − 1)
///    (√(1 + 1/n) covers both the year-to-year spread and the uncertainty in x̄).
///
/// 3. For a candidate day d:
///        H0: the last kill night falls on or after d   (not safe to sow yet)
///        H1: the last kill night falls before d        (safe to sow)
///        p-value = P(X_new ≥ d)    → upper tail, one-sided
///        Reject H0 when p ≤ alpha.
///
/// 4. The earliest safe sowing date is the first day where H0 is rejected:
///        d* = x̄ + t(1 − alpha, n − 1) · s · √(1 + 1/n)
///    Smaller alpha → larger t-value → later, more cautious date.
/// </remarks>
public static class StatisticsService
{
    private const int SpringEndMonth = 6;   // Spring counted 1 Jan – 30 Jun (northern hemisphere)
    private const int MinColdSeasons = 3;   // The minimum number of years we need the temp to actually drop below killing temp. If we dont
                                            // have enough years we dont get a meaningful standard deviation

    // The risk the user may choose, in whole percent (alpha = risk / 100). Used by the form AND by the controller's check.
    // Above 50 % the date would come before the median last kill night; below 1 % we rely too much on the normal assumption's tail.
    public const int MinRiskPercent = 1;
    public const int MaxRiskPercent = 20;
    public const int DefaultRiskPercent = 5;

    /// <param name="days">Historical daily minimum temperatures.</param>
    /// <param name="crop">Crop whose KillTemp is the killing temperature.</param>
    /// <param name="alpha">Significance level, e.g. 0.05 = 5 % risk of a killing night after the returned date.</param>
    /// <param name="year">The year we want to find the earliest sowing date for. Only used to turn the calculated day into a date, has nothing to do with in the statistics.</param>
    /// <returns>The earliest safe sowing date in the given year.</returns>
    public static DateTime CalculateStatistics(List<Day> days, Crop crop, double alpha, int year)
    {
        if (crop.KillTemp is not double killTemp) // since KillTemp is a double? so in theory it can be null, thats what we check here
        {
            throw new ArgumentException($"Crop '{crop.Name}' has no KillTemp, so it has no killing temperature.", nameof(crop));
        }
        if (alpha is <= 0 or >= 1)
        {
            throw new ArgumentOutOfRangeException(nameof(alpha), "Alpha must be between 0 and 1 (e.g. 0.05).");
        }

        // STEP 1: LAST KILLING-TEMPERATURE DAY IN EACH SPRING
        List<int> lastKillNightPerSpring = LastKillNightPerSpring(days, killTemp);
        int n = lastKillNightPerSpring.Count;

        if (n < MinColdSeasons)
        {
            // in theory this should never happen since we have a check in SowingController
            // but fine to have as a backup
            throw new InvalidOperationException(
                $"Only {n} springs reached {killTemp} °C, too few to estimate a safe sowing date.");
        }

        // STEP 2: SAMPLE STATISTICS
        double mean = lastKillNightPerSpring.Average();
        double sd = StandardDeviation(lastKillNightPerSpring, mean);

        // STEP 4: CRITICAL DAY FOR THE ONE-SIDED (UPPER TAIL) TEST
        double tCritical = StudentT.InvCDF(0, 1, n - 1, 1 - alpha);
        double criticalDay = mean + tCritical * sd * Math.Sqrt(1 + 1.0 / n);

        // ROUND UP SO THE RETURNED DAY ITSELF STILL HAS p ≤ alpha
        return ToDate(year, (int)Math.Ceiling(criticalDay));
    }

    /// <summary>
    /// Runs the test AND collects everything the Results page shows (the history for the chart,
    /// the median last kill night and how much data we had) into one SowingResult.
    /// This keeps the calculations here, so the controller only has to coordinate.
    /// </summary>
    /// <param name="city">Only passed through, so the page can show the city's name.</param>
    public static SowingResult CreateSowingResult(List<Day> days, City city, Crop crop, double alpha, int year)
    {
        if (crop.KillTemp is not double killTemp)
        {
            throw new ArgumentException($"Crop '{crop.Name}' has no KillTemp, so it has no killing temperature.", nameof(crop));
        }

        DateTime sowingDate = CalculateStatistics(days, crop, alpha, year);
        List<int> lastKillNightPerSpring = LastKillNightPerSpring(days, killTemp);

        return new SowingResult
        {
            City = city,
            Crop = crop,
            SowingDate = sowingDate,
            Alpha = alpha,
            LastKillNightPerSpring = lastKillNightPerSpring,
            SpringsOfData = days.Select(day => day.Date.Year).Distinct().Count(),
            FirstYear = days.Min(day => day.Date.Year),
            LastYear = days.Max(day => day.Date.Year),
            MedianLastKillNight = ToDate(year, Median(lastKillNightPerSpring))
        };
    }

    /// <summary>
    /// True if enough springs reach the crop's kill temperature to run the test (at least MinColdSeasons).
    /// The controller asks this BEFORE calling CalculateStatistics, so a mild city gives a friendly
    /// message instead of an exception.
    /// </summary>
    public static bool HasEnoughColdSprings(List<Day> days, Crop crop)
    {
        if (crop.KillTemp is not double killTemp)
        {
            return false;
        }

        List<int> lastKillNightPerSpring = LastKillNightPerSpring(days, killTemp);
        return lastKillNightPerSpring.Count >= MinColdSeasons;
    }

    /// <summary>
    /// The spring we're sowing for: this year until 30 June, otherwise next year.
    /// Takes today's date as a parameter (instead of reading DateTime.Today inside),
    /// so tests can pass in any date and know the answer.
    /// </summary>
    public static int NextSpringYear(DateTime today)
    {
        if (today.Month <= SpringEndMonth)
        {
            return today.Year;
        }
        return today.Year + 1;
    }

    /// <summary>
    /// The last day of the most recent spring that is completely over, e.g. 30 June 2026 if today is 25 Nov 2026
    /// or 15 Apr 2027. Weather data is fetched up to this date, so every spring in the test is complete:
    /// a spring that is still going on might not have had its last kill night yet, which would give a too-early date.
    /// </summary>
    public static DateTime LastFinishedSpringEnd(DateTime today)
    {
        int year = NextSpringYear(today) - 1;
        int lastDay = DateTime.DaysInMonth(year, SpringEndMonth); // 30 for June
        return new DateTime(year, SpringEndMonth, lastDay);
    }

    /// <summary>
    /// Day of year as if every year were a non-leap year (1 Jan = 1, 1 Mar = 60),
    /// so the same calendar date always gets the same number. 29 Feb gets the same number as 1 Mar (60).
    /// If anything, this makes the sowing date a day later, never earlier, which is the safe direction.
    /// </summary>
    public static int DayIndex(DateTime date)
    {
        bool afterLeapDay = DateTime.IsLeapYear(date.Year) && date.Month > 2;
        return date.DayOfYear - (afterLeapDay ? 1 : 0);
    }

    /// <summary>
    /// Inverse of DayIndex: turns a DayIndex number (counted as if there were no 29 Feb)
    /// back into the real date in the given year, leap years included.
    /// </summary>
    public static DateTime ToDate(int year, int dayIndex)
    {
        DateTime date = new DateTime(year, 1, 1).AddDays(dayIndex - 1);
        bool pastLeapDay = DateTime.IsLeapYear(year) && dayIndex > 59;
        return pastLeapDay ? date.AddDays(1) : date;
    }

    // ---------- HELPERS ----------

    /// <summary>
    /// For each year, the DayIndex of the last day in spring with TempMin ≤ killTemp. Springs that never reach killTemp are skipped.
    /// Takes a plain double, so callers must already have checked that the crop's KillTemp isn't null.
    /// </summary>
    private static List<int> LastKillNightPerSpring(List<Day> days, double killTemp)
    {
        return days
            .Where(d => d.Date.Month <= SpringEndMonth && d.TempMin <= killTemp)
            .GroupBy(d => d.Date.Year)
            .Select(year => DayIndex(year.Max(d => d.Date)))
            .ToList();
    }

    /// <summary>
    /// The middle value when the list is sorted: half the values are below it, half above.
    /// With an even count it takes the upper of the two middle values (fine for a date shown to the user).
    /// </summary>
    private static int Median(List<int> values)
    {
        List<int> sorted = values.Order().ToList();
        return sorted[sorted.Count / 2];
    }

    /// <summary>Sample standard deviation (divides by n − 1).</summary>
    private static double StandardDeviation(List<int> values, double mean)
    {
        double sumOfSquares = values.Sum(x => (x - mean) * (x - mean));
        return Math.Sqrt(sumOfSquares / (values.Count - 1));
    }
}
