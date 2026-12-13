using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.ViewModels;

public class AppointmentFormViewModel
{
    [Required(ErrorMessage = "Hayvan seçiniz.")]
    [Range(1, int.MaxValue)]
    [Display(Name = "Evcil hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Range(1, int.MaxValue)]
    [Display(Name = "Hizmet")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner seçiniz.")]
    [Range(1, int.MaxValue)]
    [Display(Name = "Veteriner")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu tarihi")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Başlangıç saati seçiniz.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç saati")]
    public TimeOnly? StartTime { get; set; }
}
