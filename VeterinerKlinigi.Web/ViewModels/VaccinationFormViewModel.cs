using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.ViewModels;

public class VaccinationFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşı tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı tarih")]
    public DateOnly? VaccinationDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki doz tarihi")]
    public DateOnly? NextDoseDate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (VaccinationDate is { } date)
        {
            if (date == default || date > DateOnly.FromDateTime(DateTime.Now))
                yield return new ValidationResult("Geçerli bir aşı tarihi giriniz.", new[] { nameof(VaccinationDate) });
            if (NextDoseDate is { } next && next <= date)
                yield return new ValidationResult("Sonraki doz tarihi aşı tarihinden sonra olmalıdır.", new[] { nameof(NextDoseDate) });
        }
    }
}
