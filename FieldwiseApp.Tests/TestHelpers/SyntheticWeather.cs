using FieldwiseApp.Models;

namespace FieldwiseApp.Tests.TestHelpers;

/// <summary>Made-up weather data, so tests know exactly what the answer should be.</summary>
public static class SyntheticWeather
{
    /// <summary>
    /// 50 synthetic springs (1975–2024). Every night is −5 °C up to the "last kill night", then +8 °C.
    /// The last kill night varies around 15 April (day 105) so the data has a spread.
    /// </summary>
    public static List<Day> ColdSprings()
    {
        List<Day> days = [];
        for (int year = 1975; year < 2025; year++)
        {
            int lastKillNight = 105 + ((year % 11) - 5) * 2;   // between 4 Apr and 25 Apr
            DateTime date = new(year, 1, 1);
            while (date.Month <= 6)
            {
                int dayIndex = date.DayOfYear - (DateTime.IsLeapYear(year) && date.Month > 2 ? 1 : 0);
                days.Add(new Day { Date = date, TempMin = dayIndex <= lastKillNight ? -5 : 8 });
                date = date.AddDays(1);
            }
        }
        return days;
    }

    /// <summary>The same 50 springs, but only the first <paramref name="coldYears"/> of them freeze; the rest stay at +8 °C.</summary>
    public static List<Day> OnlySomeSpringsFreeze(int coldYears) =>
        ColdSprings().Select(day => day.Date.Year < 1975 + coldYears ? day : new Day { Date = day.Date, TempMin = 8 }).ToList();

    /// <summary>The same 50 springs, but +8 °C every night: no crop ever reaches its kill temperature.</summary>
    public static List<Day> MildSprings() =>
        ColdSprings().Select(day => new Day { Date = day.Date, TempMin = 8 }).ToList();
}
