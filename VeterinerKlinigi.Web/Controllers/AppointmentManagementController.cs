using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Authorization;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = RoleNames.Admin + "," + RoleNames.Veteriner)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AppointmentManagementController(AppointmentService appointments, IAuthorizationService authorization) : Controller
{
    private async Task<bool> AllowedAsync() => User.IsInRole(RoleNames.Admin) ||
        (await authorization.AuthorizeAsync(User, null, ActiveVeterinarianRequirement.PolicyName)).Succeeded;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!await AllowedAsync()) return Forbid();
        var items = await appointments.StaffListAsync(User);
        return items is null ? Forbid() : View(items);
    }
    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        if (!await AllowedAsync()) return Forbid();
        var page = await appointments.StaffFindAsync(User, id);
        return page is null ? NotFound() : View(page);
    }

    private async Task<IActionResult> Change(int id, Func<Task<AppointmentOperation>> operation, string message, bool deleted = false)
    {
        if (!await AllowedAsync()) return Forbid();
        if (!ModelState.IsValid) return BadRequest("Geçersiz işlem bilgisi.");
        var result = await operation();
        if (result.Missing) return NotFound();
        if (result.Code == "FORBIDDEN") return Forbid();
        if (result.Code == "INVALID_NOTE")
        {
            var page = await appointments.StaffFindAsync(User, id);
            if (page is null) return NotFound();
            ModelState.AddModelError(string.Empty, result.Error ?? "Geçersiz muayene notu.");
            return View("Details", page);
        }
        if (!result.Success) return Conflict(result.Error);
        TempData["Success"] = message;
        return deleted ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Approve([FromRoute] int id) => Change(id, () => appointments.ApproveAsync(User, id), "Randevu onaylandı.");
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Reject([FromRoute] int id) => Change(id, () => appointments.RejectAsync(User, id), "Randevu reddedildi.");
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Cancel([FromRoute] int id) => Change(id, () => appointments.CancelStaffAsync(User, id), "Randevu iptal edildi.");
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Complete([FromRoute] int id, string? examinationNote) => Change(id, () => appointments.CompleteAsync(User, id, examinationNote), "Muayene tamamlandı.");
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> SaveNote([FromRoute] int id, string? examinationNote) => Change(id, () => appointments.SaveExaminationNoteAsync(User, id, examinationNote), "Muayene notu kaydedildi.");
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Delete([FromRoute] int id) => Change(id, () => appointments.DeleteClosedAsync(User, id), "Kapalı randevu kaydı silindi.", deleted: true);
}
