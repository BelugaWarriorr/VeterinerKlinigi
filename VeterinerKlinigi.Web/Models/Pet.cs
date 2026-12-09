using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Web.Models;

public class Pet : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvan türü zorunludur.")]
    [StringLength(50)]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvan ırkı zorunludur.")]
    [StringLength(100)]
    public string Breed { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateOnly BirthDate { get; set; }

    [Range(typeof(decimal), "0.01", "10000",
        ErrorMessage = "Geçerli bir kilo değeri giriniz.")]
    public decimal Weight { get; set; }

    public IdentityUser Owner { get; set; } = null!;

    public ICollection<Vaccination> Vaccinations { get; set; }
        = new List<Vaccination>();

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (BirthDate == default ||
            BirthDate > DateOnly.FromDateTime(DateTime.Now))
        {
            yield return new ValidationResult(
                "Geçerli bir doğum tarihi giriniz.",
                new[] { nameof(BirthDate) });
        }
    }
}
