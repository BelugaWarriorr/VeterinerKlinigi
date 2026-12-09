using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class Service
{
    public int Id { get; set; }

    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(5, 480,
        ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
    public int DurationMinutes { get; set; }

    [Range(typeof(decimal), "0", "1000000",
        ErrorMessage = "Geçerli bir hizmet ücreti giriniz.")]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    public Clinic Clinic { get; set; } = null!;

    public ICollection<VeterinarianService> VeterinarianServices { get; set; }
        = new List<VeterinarianService>();

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();
}
