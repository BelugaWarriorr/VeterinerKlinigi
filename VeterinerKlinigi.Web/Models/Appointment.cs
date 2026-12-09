using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Web.Enums;

namespace VeterinerKlinigi.Web.Models;

public class Appointment : IValidatableObject
{
    public int Id { get; set; }

    public int PetId { get; set; }

    public int VeterinarianId { get; set; }

    public int ServiceId { get; set; }

    public DateTime StartDateTime { get; set; }

    public DateTime EndDateTime { get; set; }

    [Range(5, 480)]
    public int DurationMinutes { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal Price { get; set; }

    public AppointmentStatus Status { get; set; }
        = AppointmentStatus.Pending;

    [StringLength(4000)]
    public string? ExaminationNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Pet Pet { get; set; } = null!;

    public Veterinarian Veterinarian { get; set; } = null!;

    public Service Service { get; set; } = null!;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (StartDateTime == default ||
            EndDateTime <= StartDateTime)
        {
            yield return new ValidationResult(
                "Geçerli bir randevu zaman aralığı giriniz.",
                new[] { nameof(EndDateTime) });
        }

        if ((EndDateTime - StartDateTime).TotalMinutes != DurationMinutes)
        {
            yield return new ValidationResult(
                "Randevu süresi zaman aralığı ile eşleşmelidir.",
                new[] { nameof(DurationMinutes) });
        }
    }
}
