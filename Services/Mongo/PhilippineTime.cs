namespace Koinu.Services.Mongo;

public static class PhilippineTime
{
    private static readonly TimeZoneInfo PhZone = GetPhZone();

    private static TimeZoneInfo GetPhZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Manila"); }
        catch { return TimeZoneInfo.FindSystemTimeZoneById("Singapore Standard Time"); }
    }

    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, PhZone);

    public static DateTime ToPhTime(DateTime utcDate) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcDate, DateTimeKind.Utc), PhZone);
    

    public static (DateTime StartUtc, DateTime EndUtc) GetTodayUtcRange()
    {
        var todayPh = Now.Date;
        return GetUtcRangeForPhDates(todayPh, todayPh);
    }

    public static (DateTime StartUtc, DateTime EndUtc) GetUtcRangeForPhDates(DateTime fromPh, DateTime toPh)
    {
        var startPh = DateTime.SpecifyKind(fromPh.Date, DateTimeKind.Unspecified);
        var endPh = DateTime.SpecifyKind(toPh.Date.AddDays(1).AddTicks(-1), DateTimeKind.Unspecified);

        return (
            TimeZoneInfo.ConvertTimeToUtc(startPh, PhZone),
            TimeZoneInfo.ConvertTimeToUtc(endPh, PhZone)
        );
    }
}