using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Services;

public record VaccinationDto(int Id, int PetId, string PetName, string VaccineName, DateOnly VaccinationDate, DateOnly? NextDoseDate);
public record VaccinationListDto(PetDto Pet, IReadOnlyList<VaccinationDto> Vaccinations);
public record VaccinationOperation(bool Success, bool Missing = false, string? Error = null, int PetId = 0);

public class VaccinationService(ApplicationDbContext db, PetService pets)
{
    private IQueryable<Vaccination> Owned(ClaimsPrincipal actor)
    {
        var ownedPets = pets.Owned(actor);
        return db.Vaccinations.Where(v => ownedPets.Any(p => p.Id == v.PetId));
    }

    private static IQueryable<VaccinationDto> Project(IQueryable<Vaccination> query) => query.AsNoTracking()
        .Select(v => new VaccinationDto(v.Id, v.PetId, v.Pet.Name, v.VaccineName, v.VaccinationDate, v.NextDoseDate));

    public async Task<VaccinationListDto?> ListAsync(ClaimsPrincipal actor, int petId)
    {
        var pet = await pets.FindAsync(actor, petId);
        if (pet is null) return null;
        var rows = await Project(Owned(actor).Where(v => v.PetId == petId)
            .OrderByDescending(v => v.VaccinationDate).ThenByDescending(v => v.Id)).ToListAsync();
        return new(pet, rows);
    }

    public Task<VaccinationDto?> FindAsync(ClaimsPrincipal actor, int id) =>
        Project(Owned(actor).Where(v => v.Id == id)).SingleOrDefaultAsync();

    private static string? Validate(VaccinationFormViewModel input, DateOnly birth)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
            return string.Join(" ", errors.Select(e => e.ErrorMessage));
        if (input.VaccinationDate!.Value < birth) return "Aşı tarihi doğum tarihinden önce olamaz.";
        return null;
    }

    private static void Apply(Vaccination row, VaccinationFormViewModel input)
    {
        row.VaccineName = input.VaccineName.Trim();
        row.VaccinationDate = input.VaccinationDate!.Value;
        row.NextDoseDate = input.NextDoseDate;
    }

    public async Task<VaccinationOperation> CreateAsync(ClaimsPrincipal actor, int petId, VaccinationFormViewModel input)
    {
        var pet = await pets.Owned(actor).SingleOrDefaultAsync(p => p.Id == petId);
        if (pet is null) return new(false, Missing: true);
        if (Validate(input, pet.BirthDate) is { } error) return new(false, Error: error);
        var row = new Vaccination { PetId = petId };
        Apply(row, input);
        db.Vaccinations.Add(row);
        await db.SaveChangesAsync();
        return new(true, PetId: petId);
    }

    public async Task<VaccinationOperation> UpdateAsync(ClaimsPrincipal actor, int id, VaccinationFormViewModel input)
    {
        var row = await Owned(actor).Include(v => v.Pet).SingleOrDefaultAsync(v => v.Id == id);
        if (row is null) return new(false, Missing: true);
        if (Validate(input, row.Pet.BirthDate) is { } error) return new(false, Error: error);
        Apply(row, input);
        await db.SaveChangesAsync();
        return new(true, PetId: row.PetId);
    }

    public async Task<VaccinationOperation> DeleteAsync(ClaimsPrincipal actor, int id)
    {
        var row = await Owned(actor).SingleOrDefaultAsync(v => v.Id == id);
        if (row is null) return new(false, Missing: true);
        db.Vaccinations.Remove(row);
        await db.SaveChangesAsync();
        return new(true, PetId: row.PetId);
    }
}
