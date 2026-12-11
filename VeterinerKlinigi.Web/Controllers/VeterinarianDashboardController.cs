using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Authorization;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Policy = ActiveVeterinarianRequirement.PolicyName)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class VeterinarianDashboardController(VeterinarianDashboardService dashboard,
    UserManager<IdentityUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Forbid();
        var model = await dashboard.FindOwnAsync(userId);
        return model is null ? Forbid() : View(model);
    }
}
