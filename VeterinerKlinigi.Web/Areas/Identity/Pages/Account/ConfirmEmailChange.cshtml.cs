using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VeterinerKlinigi.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ConfirmEmailChangeModel : PageModel
{
    // Previously issued change-email tokens must not bypass the read-only account policy.
    // Normal registration uses ConfirmEmail, which is intentionally unchanged.
    public IActionResult OnGet() => StatusCode(StatusCodes.Status403Forbidden);
    public IActionResult OnPost() => StatusCode(StatusCodes.Status403Forbidden);
}
