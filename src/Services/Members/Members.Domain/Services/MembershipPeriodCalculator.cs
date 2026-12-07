using System;

namespace Members.Domain.Services;

public static class MembershipPeriodCalculator
{
    private const string DefaultTimeZoneId = "Asia/Kolkata";

    public static (DateOnly StartDate, DateOnly EndDate) CalculateDates(
        DateTimeOffset paidAtUtc,
        DateOnly? existingActiveEndDate,
        int durationValue,
        int durationUnit,
        string? timeZoneId = null)
    {
        if (durationValue <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationValue), "DurationValue must be positive.");
        }

        var tz = ResolveTimeZone(timeZoneId);
        var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(paidAtUtc, tz).DateTime);

        var startDate = existingActiveEndDate.HasValue && existingActiveEndDate.Value >= localDate
            ? existingActiveEndDate.Value.AddDays(1)
            : localDate;

        var endDate = durationUnit switch
        {
            1 => startDate.AddDays(durationValue - 1),
            2 => startDate.AddMonths(durationValue).AddDays(-1),
            3 => startDate.AddYears(durationValue).AddDays(-1),
            _ => throw new ArgumentOutOfRangeException(nameof(durationUnit), $"Unsupported duration unit '{durationUnit}'.")
        };

        if (endDate < startDate)
        {
            endDate = startDate;
        }

        return (startDate, endDate);
    }

    public static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        var preferred = string.IsNullOrWhiteSpace(timeZoneId) ? DefaultTimeZoneId : timeZoneId.Trim();

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(preferred);
        }
        catch (TimeZoneNotFoundException)
        {
            if (string.Equals(preferred, "Asia/Kolkata", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
                }
                catch (TimeZoneNotFoundException)
                {
                }
            }

            return TimeZoneInfo.Utc;
        }
    }
}
