using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.ViewModels;

public class ClinicWorkingHoursViewModel : IValidatableObject
{
    public List<ClinicWorkingDayViewModel> Days { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Days.Count != 7 || Days.Any(x => !Enum.IsDefined(x.DayOfWeek)) ||
            Days.Select(x => x.DayOfWeek).Distinct().Count() != 7)
        {
            yield return new ValidationResult("Haftanın yedi günü birer kez gönderilmelidir.");
        }
    }
}

public class ClinicWorkingDayViewModel : IValidatableObject
{
    public DayOfWeek DayOfWeek { get; set; }
    public bool IsClosed { get; set; }

    [Display(Name = "Açılış")]
    [DataType(DataType.Time)]
    public TimeOnly? StartTime { get; set; }

    [Display(Name = "Kapanış")]
    [DataType(DataType.Time)]
    public TimeOnly? EndTime { get; set; }

    public static string DayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => "Geçersiz gün"
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IsClosed) yield break;
        if (!StartTime.HasValue)
            yield return new ValidationResult("Açılış saati zorunludur.", new[] { nameof(StartTime) });
        if (!EndTime.HasValue)
            yield return new ValidationResult("Kapanış saati zorunludur.", new[] { nameof(EndTime) });
        if (StartTime.HasValue && EndTime.HasValue && EndTime.Value <= StartTime.Value)
            yield return new ValidationResult("Kapanış açılıştan sonra olmalıdır.", new[] { nameof(EndTime) });
    }
}
