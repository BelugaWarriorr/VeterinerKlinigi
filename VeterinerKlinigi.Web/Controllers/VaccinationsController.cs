using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Services;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = RoleNames.Uye)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class VaccinationsController(VaccinationService vaccinations, PetService pets) : Controller
{
    public async Task<IActionResult> Index([FromRoute] int id)
    {
        var model = await vaccinations.ListAsync(User, id);
        return model is null ? NotFound() : View(model);
    }

    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var row = await vaccinations.FindAsync(User, id);
        return row is null ? NotFound() : View(row);
    }

    private void SetForm(int id, int petId, string petName)
    {
        ViewData["RecordId"] = id;
        ViewData["PetId"] = petId;
        ViewData["PetName"] = petName;
    }

    public async Task<IActionResult> Create([FromRoute] int id)
    {
        var pet = await pets.FindAsync(User, id);
        if (pet is null) return NotFound();
        SetForm(id, id, pet.Name);
        return View(new VaccinationFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromRoute] int id, VaccinationFormViewModel model)
    {
        var pet = await pets.FindAsync(User, id);
        if (pet is null) return NotFound();
        SetForm(id, id, pet.Name);
        if (!ModelState.IsValid) return View(model);
        var result = await vaccinations.CreateAsync(User, id, model);
        if (result.Missing) return NotFound();
        if (!result.Success) { ModelState.AddModelError("", result.Error ?? "Aşı kaydedilemedi."); return View(model); }
        TempData["Success"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index), new { id = result.PetId });
    }

    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var row = await vaccinations.FindAsync(User, id);
        if (row is null) return NotFound();
        SetForm(id, row.PetId, row.PetName);
        return View(new VaccinationFormViewModel { VaccineName = row.VaccineName, VaccinationDate = row.VaccinationDate, NextDoseDate = row.NextDoseDate });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, VaccinationFormViewModel model)
    {
        var row = await vaccinations.FindAsync(User, id);
        if (row is null) return NotFound();
        SetForm(id, row.PetId, row.PetName);
        if (!ModelState.IsValid) return View(model);
        var result = await vaccinations.UpdateAsync(User, id, model);
        if (result.Missing) return NotFound();
        if (!result.Success) { ModelState.AddModelError("", result.Error ?? "Aşı güncellenemedi."); return View(model); }
        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { id = result.PetId });
    }

    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var row = await vaccinations.FindAsync(User, id);
        return row is null ? NotFound() : View(row);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
    {
        var result = await vaccinations.DeleteAsync(User, id);
        if (result.Missing) return NotFound();
        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { id = result.PetId });
    }
}
