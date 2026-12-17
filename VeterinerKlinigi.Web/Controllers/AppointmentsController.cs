using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Services;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = RoleNames.Uye)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AppointmentsController(AppointmentService appointments) : Controller
{
    public async Task<IActionResult> Index() => View(await appointments.ListAsync(User));
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var item = await appointments.FindAsync(User, id);
        return item is null ? NotFound() : View(item);
    }
    private async Task PrepareForm(int? id = null)
    {
        var choices = await appointments.FormOptionsAsync(User);
        ViewData["Pets"] = new SelectList(choices.Pets, "Id", "Name");
        ViewData["Services"] = new SelectList(choices.Services.Select(s => new { s.Id, Label = $"{s.Name} ({s.DurationMinutes} dk, {s.Price:0.00} TL)" }), "Id", "Label");
        ViewData["Veterinarians"] = new SelectList(choices.Veterinarians, "Id", "Name");
        ViewData["VeterinarianServices"] = System.Text.Json.JsonSerializer.Serialize(
            choices.Veterinarians.ToDictionary(v => v.Id, v => v.ServiceIds));
        ViewData["MinDate"] = choices.MinDate.ToString("yyyy-MM-dd");
        ViewData["MaxDate"] = choices.MaxDate.ToString("yyyy-MM-dd");
        ViewData["Step"] = choices.SlotIntervalMinutes * 60;
        ViewData["AppointmentId"] = id;
    }
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PrepareForm(); return View(new AppointmentFormViewModel());
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await appointments.CreateAsync(User, model);
            if (result.Missing) return NotFound();
            if (result.Success) { TempData["Success"] = "Randevu talebiniz oluşturuldu."; return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", result.Error ?? "Randevu kaydedilemedi.");
        }
        await PrepareForm(); return View(model);
    }
    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var item = await appointments.FindAsync(User, id);
        if (item is null) return NotFound();
        if (!item.CanChange) return Conflict();
        await PrepareForm(id);
        return View(new AppointmentFormViewModel { PetId = item.PetId, ServiceId = item.ServiceId,
            VeterinarianId = item.VeterinarianId, Date = DateOnly.FromDateTime(item.StartDateTime), StartTime = TimeOnly.FromDateTime(item.StartDateTime) });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, AppointmentFormViewModel model)
    {
        var item = await appointments.FindAsync(User, id);
        if (item is null) return NotFound();
        if (!item.CanChange) return Conflict();
        if (ModelState.IsValid)
        {
            var result = await appointments.UpdateAsync(User, id, model);
            if (result.Missing) return NotFound();
            if (result.Success) { TempData["Success"] = "Randevu güncellendi."; return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", result.Error ?? "Randevu güncellenemedi.");
        }
        await PrepareForm(id); return View(model);
    }
    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var item = await appointments.FindAsync(User, id);
        if (item is null) return NotFound();
        if (!item.CanChange) return Conflict();
        return View(item);
    }
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
    {
        var result = await appointments.DeleteAsync(User, id);
        if (result.Missing) return NotFound();
        if (!result.Success) return Conflict(result.Error);
        TempData["Success"] = "Randevu silindi."; return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    public async Task<IActionResult> History([FromRoute] int id)
    {
        var history = await appointments.PetHistoryAsync(User, id);
        return history is null ? NotFound() : View(history);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel([FromRoute] int id)
    {
        var result = await appointments.CancelMemberAsync(User, id);
        if (result.Missing) return NotFound();
        if (!result.Success) return Conflict(result.Error);
        TempData["Success"] = "Randevu iptal edildi.";
        return RedirectToAction(nameof(Index));
    }
    // Same-origin MVC lookup. The shared service will also back the dedicated REST API.
    [HttpGet]
    public async Task<IActionResult> AvailableSlots(int petId, int serviceId, DateOnly? date, int? veterinarianId, int? appointmentId)
    {
        if (!ModelState.IsValid || !date.HasValue || petId <= 0 || serviceId <= 0 || veterinarianId is <= 0 || appointmentId is <= 0)
            return BadRequest(new { error = "Geçerli hayvan, hizmet ve tarih seçiniz." });
        var result = await appointments.GetAvailableSlotsAsync(User, petId, serviceId, date.Value, veterinarianId, appointmentId);
        if (result.Code == "NOT_FOUND") return NotFound();
        if (result.Code is not null) return BadRequest(new { error = result.Error, code = result.Code });
        return Json(result);
    }
}
