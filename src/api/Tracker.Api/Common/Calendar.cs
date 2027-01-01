using System.Globalization;

namespace Tracker.Api.Common;

/// <summary>Today and this month in the time zone of the organisation.</summary>
public sealed class Calendar(TimeProvider time, IConfiguration configuration)
{
    private const string MonthFormat = "yyyy-MM";

    private readonly TimeZoneInfo _zone =
        TimeZoneInfo.FindSystemTimeZoneById(configuration["TimeZone"] ?? "Europe/Berlin");

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), _zone).DateTime);

    public DateOnly ThisMonth => new(Today.Year, Today.Month, 1);

    public static string Write(DateOnly month) => month.ToString(MonthFormat, CultureInfo.InvariantCulture);

    public static bool TryRead(string text, out DateOnly month) =>
        DateOnly.TryParseExact(text, MonthFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out month);
}
