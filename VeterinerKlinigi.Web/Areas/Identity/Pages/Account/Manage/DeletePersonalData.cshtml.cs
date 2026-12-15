using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Data;

namespace VeterinerKlinigi.Web.Areas.Identity.Pages.Account.Manage;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DeletePersonalDataModel(UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn, ApplicationDbContext db) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();
    public class InputModel
    {
        [Required(ErrorMessage = "Parolanızı giriniz.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }

    public bool CanDelete { get; private set; }
    public string? Reason { get; private set; }

    private async Task<bool> IsMemberOnlyAsync(IdentityUser user) =>
        await users.IsInRoleAsync(user, RoleNames.Uye) &&
        !await users.IsInRoleAsync(user, RoleNames.Admin) &&
        !await users.IsInRoleAsync(user, RoleNames.Veteriner) &&
        !await db.Veterinarians.AnyAsync(v => v.UserId == user.Id);

    private async Task CheckEligibilityAsync(IdentityUser user)
    {
        if (!await IsMemberOnlyAsync(user))
            Reason = "Yönetici ve veteriner hesapları bu ekrandan silinemez.";
        else if (await db.Pets.AnyAsync(p => p.OwnerId == user.Id))
            Reason = "Hayvan kaydı bulunan hesap silinemez. İlişkili kayıtların korunması gerekir.";
        else
            Reason = null;
        CanDelete = Reason is null;
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        await CheckEligibilityAsync(user);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Recheck roles and dependent records inside the same transaction as deletion.
        // No user ID from the request is used. The Identity store shares this scoped DbContext.
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var user = await users.GetUserAsync(User);
            if (user is null) return Challenge();
            await CheckEligibilityAsync(user);
            if (!CanDelete)
            {
                if (!await IsMemberOnlyAsync(user)) return Forbid();
                Response.StatusCode = StatusCodes.Status409Conflict;
                return Page();
            }
            if (!ModelState.IsValid) return Page();
            if (!await users.CheckPasswordAsync(user, Input.Password))
            {
                ModelState.AddModelError("Input.Password", "Parola doğru değil.");
                return Page();
            }
            var result = await users.DeleteAsync(user);
            if (!result.Succeeded)
            {
                Response.StatusCode = StatusCodes.Status409Conflict;
                ModelState.AddModelError(string.Empty, "Hesap silinemedi. Lütfen tekrar deneyiniz.");
                return Page();
            }
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            CanDelete = false;
            Reason = "Hesap silinemedi; ilişkili kayıtlar korunmuştur. Lütfen tekrar deneyiniz.";
            Response.StatusCode = StatusCodes.Status409Conflict;
            return Page();
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode is 5 or 6)
        {
            CanDelete = false;
            Reason = "Veritabanı meşgul. Lütfen tekrar deneyiniz.";
            Response.StatusCode = StatusCodes.Status409Conflict;
            return Page();
        }
        await signIn.SignOutAsync();
        return LocalRedirect("~/");
    }
}
