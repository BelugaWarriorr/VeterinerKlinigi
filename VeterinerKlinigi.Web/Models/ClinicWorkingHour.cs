using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class ClinicWorkingHour : IValidatableObject
{
    public int Id { get; set; }

    public int ClinicId { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public bool IsClosed { get; set; }

    public Clinic Clinic { get; set; } = null!;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (!IsClosed && EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(EndTime) });
        }
    }
}
