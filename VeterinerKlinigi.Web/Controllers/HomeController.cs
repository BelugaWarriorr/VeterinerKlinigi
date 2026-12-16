using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var clinic = await db.Clinics.AsNoTracking().SingleOrDefaultAsync();
        if (clinic is null)
            return View(new ClinicHomeViewModel("Pati Veteriner Kliniği", null, null, null, [], [], []));

        var services = await db.Services.AsNoTracking().Where(s => s.ClinicId == clinic.Id && s.IsActive)
            .OrderBy(s => s.Name).Select(s => new PublicService(s.Name, s.Description, s.DurationMinutes, s.Price)).ToListAsync();
        var veterinarians = await db.Veterinarians.AsNoTracking().Where(v => v.ClinicId == clinic.Id && v.IsActive)
            .OrderBy(v => v.FullName).Select(v => new PublicVeterinarian(v.FullName, v.Specializations)).ToListAsync();
        var hours = await db.ClinicWorkingHours.AsNoTracking().Where(h => h.ClinicId == clinic.Id)
            .Select(h => new PublicHours(h.DayOfWeek, h.StartTime, h.EndTime, h.IsClosed)).ToListAsync();
        return View(new ClinicHomeViewModel(clinic.Name, clinic.Address, clinic.Phone, clinic.Email,
            services, veterinarians, hours.OrderBy(h => ((int)h.Day + 6) % 7).ToList()));
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
