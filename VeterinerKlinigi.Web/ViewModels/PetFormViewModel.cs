using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace VeterinerKlinigi.Web.ViewModels;

public class PetFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Hayvan adı en fazla 50 karakter olabilir.")]
    [Display(Name = "Hayvan adı")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Species { get; set; } = "";

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = "";

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [RegularExpression(@"^(?:[0-9]{1,4}(?:[.,][0-9]{1,2})?|10000(?:[.,]0{1,2})?)$", ErrorMessage = "En fazla iki ondalık basamaklı kilo giriniz.")]
    [Display(Name = "Kilo (kg)")]
    public string Weight { get; set; } = "";

    public bool TryGetWeight(out decimal weight) =>
        decimal.TryParse(Weight?.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out weight)
        && weight >= 0.01m && weight <= 10000m;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (BirthDate is { } date && (date == default || date > DateOnly.FromDateTime(DateTime.Now)))
            yield return new ValidationResult("Doğum tarihi gelecekte olamaz; geçerli bir tarih giriniz.", new[] { nameof(BirthDate) });
        if (!TryGetWeight(out _))
            yield return new ValidationResult("Kilo 0,01 ile 10.000 kg arasında olmalıdır.", new[] { nameof(Weight) });
    }
}
