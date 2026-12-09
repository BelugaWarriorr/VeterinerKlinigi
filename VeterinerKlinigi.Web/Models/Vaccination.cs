using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class Vaccination : IValidatableObject
{
    public int Id { get; set; }

    public int PetId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    public string VaccineName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateOnly VaccinationDate { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? NextDoseDate { get; set; }

    public Pet Pet { get; set; } = null!;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (VaccinationDate == default ||
            VaccinationDate > DateOnly.FromDateTime(DateTime.Now))
        {
            yield return new ValidationResult(
                "Geçerli bir aşı tarihi giriniz.",
                new[] { nameof(VaccinationDate) });
        }

        if (NextDoseDate.HasValue &&
            NextDoseDate.Value <= VaccinationDate)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi aşı tarihinden sonra olmalıdır.",
                new[] { nameof(NextDoseDate) });
        }
    }
}
