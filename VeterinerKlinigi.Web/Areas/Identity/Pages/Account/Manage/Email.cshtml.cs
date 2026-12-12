using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VeterinerKlinigi.Web.Areas.Identity.Pages.Account.Manage;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class EmailModel(UserManager<IdentityUser> users) : PageModel
{
    public string CurrentEmail { get; private set; } = "";
    public async Task<IActionResult> OnGetAsync()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        CurrentEmail = user.Email ?? "";
        return Page();
    }

    // Reject direct requests to the former Identity handlers as well as the default POST.
    public IActionResult OnPost() => Forbid();
    public IActionResult OnPostChangeEmail() => Forbid();
    public IActionResult OnPostSendVerificationEmail() => Forbid();
}
