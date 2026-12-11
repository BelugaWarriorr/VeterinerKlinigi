using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class ClinicController(ApplicationDbContext context, VeterinerKlinigi.Web.Services.VeterinarianScheduleService schedules) : Controller
{
    public async Task<IActionResult> Index()
    {
        var clinic = await context.Clinics.AsNoTracking()
            .Include(x => x.WorkingHours).SingleOrDefaultAsync();
        return clinic is null ? NotFound() : View(clinic);
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var clinic = await context.Clinics.AsNoTracking().SingleOrDefaultAsync();
        if (clinic is null) return NotFound();
        return View(new ClinicEditViewModel
        {
            Name = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone,
            Email = clinic.Email
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ClinicEditViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var clinic = await context.Clinics.SingleOrDefaultAsync();
        if (clinic is null) return NotFound();
        clinic.Name = model.Name.Trim();
        clinic.Address = model.Address.Trim();
        clinic.Phone = model.Phone.Trim();
        clinic.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
        await context.SaveChangesAsync();
        TempData["Success"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> WorkingHours()
    {
        var clinic = await context.Clinics.AsNoTracking()
            .Include(x => x.WorkingHours).SingleOrDefaultAsync();
        if (clinic is null) return NotFound();
        var existing = clinic.WorkingHours.ToDictionary(x => x.DayOfWeek);
        var model = new ClinicWorkingHoursViewModel();
        foreach (var day in Enum.GetValues<DayOfWeek>().OrderBy(x => ((int)x + 6) % 7))
        {
            existing.TryGetValue(day, out var hour);
            model.Days.Add(new ClinicWorkingDayViewModel
            {
                DayOfWeek = day,
                IsClosed = hour?.IsClosed ?? true,
                StartTime = hour is null || hour.IsClosed ? null : hour.StartTime,
                EndTime = hour is null || hour.IsClosed ? null : hour.EndTime
            });
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WorkingHours(ClinicWorkingHoursViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        await using var transaction = await context.Database.BeginTransactionAsync();
        var clinic = await context.Clinics.Include(x => x.WorkingHours).SingleOrDefaultAsync();
        if (clinic is null) return NotFound();
        var error = await schedules.ValidateClinicHoursAsync(clinic.Id, model);
        if (error is not null) { ModelState.AddModelError(string.Empty, error); return View(model); }
        var existing = clinic.WorkingHours.ToDictionary(x => x.DayOfWeek);
        foreach (var day in model.Days)
        {
            if (!existing.TryGetValue(day.DayOfWeek, out var hour))
            {
                hour = new ClinicWorkingHour { DayOfWeek = day.DayOfWeek };
                clinic.WorkingHours.Add(hour);
            }
            hour.IsClosed = day.IsClosed;
            hour.StartTime = day.IsClosed ? TimeOnly.MinValue : day.StartTime!.Value;
            hour.EndTime = day.IsClosed ? TimeOnly.MinValue : day.EndTime!.Value;
        }
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "Çalışma saatleri güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
