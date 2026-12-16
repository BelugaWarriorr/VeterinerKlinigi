using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace VeterinerKlinigi.Web.ViewModels;

// Deliberately generous input limits, not veterinary reference intervals.
public static class PetInputPolicy
{
    public const int GeneralYears = 200, CatYears = 40, DogYears = 40;
    public const int GeneralKg = 1000, CatKg = 30, DogKg = 200;
    public static (int Years, int Kg) Limits(string? species)
    {
        var value = (species ?? "").Trim().ToLower(CultureInfo.GetCultureInfo("tr-TR"));
        return value switch
        {
            "kedi" or "cat" => (CatYears, CatKg),
            "köpek" or "kopek" or "dog" => (DogYears, DogKg),
            _ => (GeneralYears, GeneralKg)
        };
    }
}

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
    [RegularExpression(@"^(?:[0-9]{1,4}(?:[.,][0-9]{1,3})?)$", ErrorMessage = "En fazla üç ondalık basamaklı kilo giriniz.")]
    [Display(Name = "Kilo (kg)")]
    public string Weight { get; set; } = "";

    public bool TryGetWeight(out decimal weight) =>
        decimal.TryParse(Weight?.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out weight)
        && weight >= 0.001m && weight <= PetInputPolicy.Limits(Species).Kg;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var limits = PetInputPolicy.Limits(Species);
        if (BirthDate is { } date && (date > today || date < today.AddYears(-limits.Years)))
            yield return new ValidationResult($"Doğum tarihi gelecekte veya {limits.Years} yıldan daha eski olamaz.", new[] { nameof(BirthDate) });
        if (!TryGetWeight(out _))
            yield return new ValidationResult($"Kilo 0,001 ile {limits.Kg} kg arasında olmalıdır.", new[] { nameof(Weight) });
    }
}
