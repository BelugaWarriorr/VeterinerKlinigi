using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.ViewModels;

public class VeterinarianEditViewModel
{
    [Required(ErrorMessage = "Veteriner adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(500)]
    [Display(Name = "Uzmanlık alanları")]
    public string Specializations { get; set; } = string.Empty;

    [Display(Name = "Aktif veteriner")]
    public bool IsActive { get; set; } = true;
}

public class VeterinarianCreateViewModel : VeterinarianEditViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [StringLength(256)]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre 6–100 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Geçici şifre")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarını giriniz.")]
    [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre tekrarı")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
