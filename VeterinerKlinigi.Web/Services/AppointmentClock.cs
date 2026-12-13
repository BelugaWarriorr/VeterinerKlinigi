using Microsoft.Extensions.Options;

namespace VeterinerKlinigi.Web.Services;

public sealed class AppointmentSettings
{
    public int MaxAdvanceDays { get; set; } = 15;
    public int SlotIntervalMinutes { get; set; } = 15;
}

// Store appointment wall-clock values as Turkey-local DateTime (Kind.Unspecified).
// CreatedAt remains UTC. Never depend on the host machine's local timezone.
public sealed class AppointmentClock(TimeProvider time, IOptions<AppointmentSettings> options)
{
    private static readonly TimeZoneInfo Turkey = FindTurkey();
    private static TimeZoneInfo FindTurkey()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time"); }
    }
    public DateTime Now => TimeZoneInfo.ConvertTime(time.GetUtcNow(), Turkey).DateTime;
    public DateOnly Today => DateOnly.FromDateTime(Now);
    public DateTime UtcNow => time.GetUtcNow().UtcDateTime;
    public int MaxAdvanceDays => options.Value.MaxAdvanceDays;
    public int SlotIntervalMinutes => options.Value.SlotIntervalMinutes;
}
