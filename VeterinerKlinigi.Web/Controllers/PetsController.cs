using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Services;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = RoleNames.Uye)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PetsController(PetService pets) : Controller
{
    public async Task<IActionResult> Index() => View(await pets.ListAsync(User));

    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var pet = await pets.FindAsync(User, id);
        return pet is null ? NotFound() : View(pet);
    }

    public IActionResult Create() => View(new PetFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await pets.CreateAsync(User, model);
        if (!result.Success) { ModelState.AddModelError("", result.Error ?? "Hayvan kaydedilemedi."); return View(model); }
        TempData["Success"] = "Hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var pet = await pets.FindAsync(User, id);
        if (pet is null) return NotFound();
        ViewData["PetId"] = id;
        return View(new PetFormViewModel { Name = pet.Name, Species = pet.Species, Breed = pet.Breed,
            BirthDate = pet.BirthDate, Weight = pet.Weight.ToString("0.###", CultureInfo.InvariantCulture) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, PetFormViewModel model)
    {
        if (await pets.FindAsync(User, id) is null) return NotFound();
        ViewData["PetId"] = id;
        if (!ModelState.IsValid) return View(model);
        var result = await pets.UpdateAsync(User, id, model);
        if (result.Missing) return NotFound();
        if (!result.Success) { ModelState.AddModelError("", result.Error ?? "Hayvan güncellenemedi."); return View(model); }
        TempData["Success"] = "Hayvan güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var pet = await pets.FindAsync(User, id);
        return pet is null ? NotFound() : View(pet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
    {
        var result = await pets.DeleteAsync(User, id);
        if (result.Missing) return NotFound();
        if (!result.Success)
        {
            var pet = await pets.FindAsync(User, id);
            if (pet is null) return NotFound();
            ModelState.AddModelError("", result.Error ?? "Hayvan silinemedi.");
            return View("Delete", pet);
        }
        TempData["Success"] = "Hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }
}
