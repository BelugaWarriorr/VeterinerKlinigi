using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Data;

namespace VeterinerKlinigi.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly ApplicationDbContext _context;
    private readonly IEmailSender _emailSender;

    public RegisterModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        ApplicationDbContext context,
        IEmailSender emailSender)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _emailSender = emailSender;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string ReturnUrl { get; set; } = "/";

    public class InputModel
    {
        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(256)]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 6,
            ErrorMessage = "Şifre 6 ile 100 karakter arasında olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre tekrarını giriniz.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre Tekrarı")]
        [Compare(nameof(Password),
            ErrorMessage = "Şifreler eşleşmiyor.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = Url.IsLocalUrl(returnUrl)
            ? returnUrl!
            : Url.Content("~/");
    }

    public async Task<IActionResult> OnPostAsync(
        string? returnUrl = null)
    {
        ReturnUrl = Url.IsLocalUrl(returnUrl)
            ? returnUrl!
            : Url.Content("~/");

        if (!ModelState.IsValid)
            return Page();

        var email = Input.Email.Trim();

        if (string.Equals(
            email,
            "b241200038@sakarya.edu.tr",
            StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                "Input.Email",
                "Bu e-posta adresi kayıt için kullanılamaz.");

            return Page();
        }

        var user = new IdentityUser
        {
            UserName = email,
            Email = email
        };

        await using (var transaction =
            await _context.Database.BeginTransactionAsync())
        {
            var result = await _userManager.CreateAsync(
                user, Input.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty, error.Description);
                }

                return Page();
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user, RoleNames.Uye);

            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Kullanıcı rolü atanamadı.");

                return Page();
            }

            await transaction.CommitAsync();
        }

        var userId = await _userManager.GetUserIdAsync(user);

        var code = await _userManager
            .GenerateEmailConfirmationTokenAsync(user);

        code = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(code));

        var callbackUrl = Url.Page(
            "/Account/ConfirmEmail",
            pageHandler: null,
            values: new
            {
                area = "Identity",
                userId,
                code,
                returnUrl = ReturnUrl
            },
            protocol: Request.Scheme);

        await _emailSender.SendEmailAsync(
            email,
            "Hesabınızı doğrulayın",
            $"Hesabınızı doğrulamak için " +
            $"<a href='{HtmlEncoder.Default.Encode(callbackUrl!)}'>" +
            $"buraya tıklayın.</a>");

        if (_userManager.Options.SignIn.RequireConfirmedAccount)
        {
            return RedirectToPage(
                "./RegisterConfirmation",
                new { email, returnUrl = ReturnUrl });
        }

        await _signInManager.SignInAsync(
            user, isPersistent: false);

        return LocalRedirect(ReturnUrl);
    }
}