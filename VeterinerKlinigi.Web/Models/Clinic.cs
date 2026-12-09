using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class Clinic
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(256)]
    public string? Email { get; set; }

    public ICollection<ClinicWorkingHour> WorkingHours { get; set; }
        = new List<ClinicWorkingHour>();

    public ICollection<Service> Services { get; set; }
        = new List<Service>();

    public ICollection<Veterinarian> Veterinarians { get; set; }
        = new List<Veterinarian>();
}
