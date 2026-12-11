using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Services;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class VeterinarianSchedulesController(VeterinarianScheduleService service) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int id)
    {
        var model = await service.FindAsync(id);
        return model is null ? NotFound() : View(model);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Assignments(int id, int[] serviceIds)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.SetServicesAsync(id, serviceIds);
        if (result.Missing) return NotFound();
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Hizmet atamaları güncellendi." : result.Error;
        return RedirectToAction(nameof(Index), new { id });
    }
    [HttpGet]
    public async Task<IActionResult> Availability(int id, int? intervalId)
    {
        var schedule = await service.FindAsync(id);
        if (schedule is null) return NotFound();
        var item = schedule.Intervals.SingleOrDefault(x => x.Id == intervalId);
        if (intervalId.HasValue && item is null) return NotFound();
        SetViewData(id, intervalId, schedule.FullName);
        return View(item is null ? new AvailabilityFormViewModel() : new AvailabilityFormViewModel { DayOfWeek = item.DayOfWeek, StartTime = item.StartTime, EndTime = item.EndTime });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Availability(int id, int? intervalId, AvailabilityFormViewModel model)
    {
        var schedule = await service.FindAsync(id);
        if (schedule is null || (intervalId.HasValue && !schedule.Intervals.Any(x => x.Id == intervalId))) return NotFound();
        SetViewData(id, intervalId, schedule.FullName);
        if (!ModelState.IsValid) return View(model);
        var result = await service.SaveIntervalAsync(id, intervalId, model.DayOfWeek, model.StartTime, model.EndTime);
        if (result.Missing) return NotFound();
        if (!result.Success) { ModelState.AddModelError(string.Empty, result.Error!); return View(model); }
        TempData["Success"] = "Müsaitlik kaydedildi.";
        return RedirectToAction(nameof(Index), new { id });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id, int intervalId)
    {
        if (!ModelState.IsValid) return BadRequest();
        var result = await service.DeleteIntervalAsync(id, intervalId);
        if (result.Missing) return NotFound();
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Müsaitlik silindi." : result.Error;
        return RedirectToAction(nameof(Index), new { id });
    }
    private void SetViewData(int id, int? intervalId, string name)
    {
        ViewData["VetId"] = id; ViewData["IntervalId"] = intervalId; ViewData["VetName"] = name;
    }
}
