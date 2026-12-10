using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.ViewModels;

public class ServiceFormViewModel
{
    [Display(Name = "Hizmet adı")]
    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "En fazla 100 karakter giriniz.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Açıklama")]
    [StringLength(500, ErrorMessage = "En fazla 500 karakter giriniz.")]
    public string? Description { get; set; }

    [Display(Name = "Süre (dakika)")]
    [Required(ErrorMessage = "Hizmet süresi zorunludur.")]
    [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
    public int? DurationMinutes { get; set; }

    [Display(Name = "Ücret (TL)")]
    [Required(ErrorMessage = "Ücret zorunludur.")]
    [RegularExpression(@"^(?:[0-9]{1,6}(?:[.,][0-9]{1,2})?|1000000(?:[.,]0{1,2})?)$", ErrorMessage = "0 ile 1.000.000 TL arasında, en fazla iki ondalık basamaklı ücret giriniz.")]
    public string Price { get; set; } = string.Empty;

    [Display(Name = "Aktif hizmet")]
    public bool IsActive { get; set; } = true;
}
