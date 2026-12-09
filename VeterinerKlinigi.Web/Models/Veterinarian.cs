using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Web.Models;

public class Veterinarian
{
    public int Id { get; set; }

    public int ClinicId { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Veteriner adı zorunludur.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Specializations { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public Clinic Clinic { get; set; } = null!;

    public IdentityUser User { get; set; } = null!;

    public ICollection<VeterinarianService> VeterinarianServices { get; set; }
        = new List<VeterinarianService>();

    public ICollection<VeterinarianAvailability> Availabilities { get; set; }
        = new List<VeterinarianAvailability>();

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();
}
