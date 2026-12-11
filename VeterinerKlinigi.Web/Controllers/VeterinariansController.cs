using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Services;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class VeterinariansController(VeterinarianProfileService service) : Controller
{
    public async Task<IActionResult> Index() => View(await service.ListAsync());
    public async Task<IActionResult> Details(int id)
    {
        var item = await service.FindAsync(id);
        return item == null ? NotFound() : View(item);
    }
    [HttpGet]
    public IActionResult Create() => View(new VeterinarianCreateViewModel());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await service.CreateAsync(Input(model), model.Email, model.Password);
        if (!result.Success) { ModelState.AddModelError(string.Empty, result.Error!); return View(model); }
        TempData["Success"] = "Veteriner hesabı ve profili oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await service.FindAsync(id);
        if (item == null) return NotFound();
        return View(new VeterinarianEditViewModel { FullName = item.FullName, Specializations = item.Specializations, IsActive = item.IsActive });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianEditViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await service.UpdateAsync(id, Input(model));
        if (result.Missing) return NotFound();
        if (!result.Success) { ModelState.AddModelError(string.Empty, result.Error!); return View(model); }
        TempData["Success"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await service.FindAsync(id);
        return item == null ? NotFound() : View(item);
    }
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await service.DeleteAsync(id);
        if (result.Missing) return NotFound();
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Veteriner ve hesabı silindi." : result.Error;
        return RedirectToAction(nameof(Index));
    }
    private static VeterinarianProfileInput Input(VeterinarianEditViewModel model) => new(model.FullName, model.Specializations, model.IsActive);
}
