using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class ServicesController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var services = await context.Services.AsNoTracking()
            .OrderBy(x => x.Name).ToListAsync();
        return View(services);
    }

    public async Task<IActionResult> Details(int id)
    {
        var service = await context.Services.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        return service is null ? NotFound() : View(service);
    }

    [HttpGet]
    public IActionResult Create() => View(new ServiceFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        if (!TryValidatePrice(model, out var price)) return View(model);
        var clinic = await context.Clinics.SingleOrDefaultAsync();
        if (clinic is null) return NotFound();
        var service = new Service { ClinicId = clinic.Id };
        ApplyForm(service, model, price);
        context.Services.Add(service);
        await context.SaveChangesAsync();
        TempData["Success"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await context.Services.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (service is null) return NotFound();
        return View(new ServiceFormViewModel
        {
            Name = service.Name,
            Description = service.Description,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price.ToString("0.##", CultureInfo.InvariantCulture),
            IsActive = service.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceFormViewModel model)
    {
        var service = await context.Services.SingleOrDefaultAsync(x => x.Id == id);
        if (service is null) return NotFound();
        if (!TryValidatePrice(model, out var price)) return View(model);
        ApplyForm(service, model, price);
        await context.SaveChangesAsync();
        TempData["Success"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await context.Services.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (service is null) return NotFound();
        ViewData["HasReferences"] = await HasReferences(id);
        return View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var service = await context.Services.SingleOrDefaultAsync(x => x.Id == id);
        if (service is null) return NotFound();
        if (await HasReferences(id))
        {
            TempData["Error"] = "Bu hizmet randevu veya veteriner kaydına bağlıdır. Silmek yerine pasife alabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }
        context.Services.Remove(service);
        try
        {
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Hizmet silinemedi. İlişkili kayıtları kontrol ediniz.";
            return RedirectToAction(nameof(Index));
        }
        TempData["Success"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> HasReferences(int id) =>
        await context.Appointments.AnyAsync(x => x.ServiceId == id) ||
        await context.VeterinarianServices.AnyAsync(x => x.ServiceId == id);

    private bool TryValidatePrice(ServiceFormViewModel model, out decimal price)
    {
        price = 0;
        if (!ModelState.IsValid) return false;
        if (!decimal.TryParse(model.Price.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out price) || price < 0 || price > 1000000 ||
            decimal.Round(price, 2) != price)
        {
            ModelState.AddModelError(nameof(model.Price), "Geçerli bir hizmet ücreti giriniz.");
            return false;
        }
        return true;
    }

    private static void ApplyForm(Service service, ServiceFormViewModel model, decimal price)
    {
        service.Name = model.Name.Trim();
        service.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        service.DurationMinutes = model.DurationMinutes!.Value;
        service.Price = price;
        service.IsActive = model.IsActive;
    }
}
