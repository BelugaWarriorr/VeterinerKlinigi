using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Services;

public record PetDto(int Id, string Name, string Species, string Breed, DateOnly BirthDate, decimal Weight, bool HasHistory);
public record PetOperation(bool Success, bool Missing = false, string? Error = null);

// Pass the authenticated principal, never an owner ID supplied by the client.
public class PetService(ApplicationDbContext db, UserManager<IdentityUser> users)
{
    private string OwnerId(ClaimsPrincipal actor) =>
        actor.Identity?.IsAuthenticated == true && actor.IsInRole(RoleNames.Uye)
        && users.GetUserId(actor) is { Length: > 0 } id
            ? id : throw new UnauthorizedAccessException();

    internal IQueryable<Pet> Owned(ClaimsPrincipal actor)
    {
        var ownerId = OwnerId(actor);
        return db.Pets.Where(p => p.OwnerId == ownerId);
    }

    private static IQueryable<PetDto> Project(IQueryable<Pet> query) => query.AsNoTracking()
        .Select(p => new PetDto(p.Id, p.Name, p.Species, p.Breed, p.BirthDate, p.Weight,
            p.Vaccinations.Any() || p.Appointments.Any()));

    public Task<List<PetDto>> ListAsync(ClaimsPrincipal actor) =>
        Project(Owned(actor).OrderBy(p => p.Name).ThenBy(p => p.Id)).ToListAsync();

    public Task<PetDto?> FindAsync(ClaimsPrincipal actor, int id) =>
        Project(Owned(actor).Where(p => p.Id == id)).SingleOrDefaultAsync();

    private static string? Validate(PetFormViewModel input)
    {
        var errors = new List<ValidationResult>();
        return Validator.TryValidateObject(input, new ValidationContext(input), errors, true)
            ? null : string.Join(" ", errors.Select(e => e.ErrorMessage));
    }

    private static void Apply(Pet pet, PetFormViewModel input)
    {
        input.TryGetWeight(out var weight);
        pet.Name = input.Name.Trim();
        pet.Species = input.Species.Trim();
        pet.Breed = input.Breed.Trim();
        pet.BirthDate = input.BirthDate!.Value;
        pet.Weight = weight;
    }

    public async Task<PetOperation> CreateAsync(ClaimsPrincipal actor, PetFormViewModel input)
    {
        var owner = OwnerId(actor);
        if (Validate(input) is { } error) return new(false, Error: error);
        var pet = new Pet { OwnerId = owner };
        Apply(pet, input);
        db.Pets.Add(pet);
        await db.SaveChangesAsync();
        return new(true);
    }

    public async Task<PetOperation> UpdateAsync(ClaimsPrincipal actor, int id, PetFormViewModel input)
    {
        var pet = await Owned(actor).SingleOrDefaultAsync(p => p.Id == id);
        if (pet is null) return new(false, Missing: true);
        if (Validate(input) is { } error) return new(false, Error: error);
        if (await db.Vaccinations.AnyAsync(v => v.PetId == id && v.VaccinationDate < input.BirthDate!.Value))
            return new(false, Error: "Doğum tarihi mevcut aşı kayıtlarından sonra olamaz.");
        Apply(pet, input);
        await db.SaveChangesAsync();
        return new(true);
    }

    public async Task<PetOperation> DeleteAsync(ClaimsPrincipal actor, int id)
    {
        var pet = await Owned(actor).SingleOrDefaultAsync(p => p.Id == id);
        if (pet is null) return new(false, Missing: true);
        if (await db.Vaccinations.AnyAsync(v => v.PetId == id) || await db.Appointments.AnyAsync(a => a.PetId == id))
            return new(false, Error: "Aşı veya randevu geçmişi olan hayvan silinemez.");
        db.Pets.Remove(pet);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return new(false, Error: "Hayvan silinemedi; ilişkili kayıtları kontrol ediniz."); }
        return new(true);
    }
}
