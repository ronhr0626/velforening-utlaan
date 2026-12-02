namespace Utlaan.Web.Helpers;

// Converts times to Norwegian time (handles summer/winter time automatically),
// regardless of which time zone the server runs in
public static class OsloTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    // Current time in Norway
    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);

    // Convert a UTC time from the database to Norwegian time
    public static DateTime ToOslo(this DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
}
