using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class VeterinarianAvailability : IValidatableObject
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public Veterinarian Veterinarian { get; set; } = null!;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(EndTime) });
        }
    }
}
