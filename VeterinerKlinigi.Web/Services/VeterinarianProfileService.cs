using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Enums;

namespace VeterinerKlinigi.Web.Services;

public record VeterinarianProfileInput(string FullName, string Specializations, bool IsActive);
public record VeterinarianProfileDto(int Id, string FullName, string Specializations, string Email, bool IsActive);
public record VeterinarianOperation(bool Success, string? Error = null, bool Missing = false);

// Administrative operations: callers must enforce Admin authorization.
public class VeterinarianProfileService(ApplicationDbContext db, UserManager<IdentityUser> users)
{
    public Task<List<VeterinarianProfileDto>> ListAsync() => db.Veterinarians.AsNoTracking()
        .OrderBy(v => v.FullName)
        .Select(v => new VeterinarianProfileDto(v.Id, v.FullName, v.Specializations, v.User.Email ?? "", v.IsActive))
        .ToListAsync();

    public Task<VeterinarianProfileDto?> FindAsync(int id) => db.Veterinarians.AsNoTracking()
        .Where(v => v.Id == id)
        .Select(v => new VeterinarianProfileDto(v.Id, v.FullName, v.Specializations, v.User.Email ?? "", v.IsActive))
        .SingleOrDefaultAsync();

    public async Task<VeterinarianOperation> CreateAsync(VeterinarianProfileInput input, string email, string password)
    {
        var error = Validate(input);
        if (error != null) return new(false, error);
        email = email.Trim();
        if (string.Equals(email, "b241200038@sakarya.edu.tr", StringComparison.OrdinalIgnoreCase))
            return new(false, "Bu e-posta kullanılamaz.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var clinic = await db.Clinics.SingleOrDefaultAsync();
        if (clinic == null) return new(false, "Klinik bulunamadı.");
        if (await users.FindByEmailAsync(email) != null || await users.FindByNameAsync(email) != null)
            return new(false, "Bu e-posta zaten kullanılıyor.");
        var user = new IdentityUser { Email = email, UserName = email, EmailConfirmed = true, LockoutEnabled = true };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded) return Failure(result);
        if (input.IsActive)
        {
            result = await users.AddToRoleAsync(user, RoleNames.Veteriner);
            if (!result.Succeeded) return Failure(result);
        }
        db.Veterinarians.Add(new Veterinarian { ClinicId = clinic.Id, UserId = user.Id,
            FullName = input.FullName.Trim(), Specializations = input.Specializations.Trim(), IsActive = input.IsActive });
        try { await db.SaveChangesAsync(); await tx.CommitAsync(); }
        catch (DbUpdateException) { return new(false, "Veteriner kaydedilemedi."); }
        return new(true);
    }

    public async Task<VeterinarianOperation> UpdateAsync(int id, VeterinarianProfileInput input)
    {
        var error = Validate(input);
        if (error != null) return new(false, error);
        await using var tx = await db.Database.BeginTransactionAsync();
        var vet = await db.Veterinarians.Include(v => v.User).SingleOrDefaultAsync(v => v.Id == id);
        if (vet == null) return new(false, "Veteriner bulunamadı.", true);
        if (!input.IsActive && await db.Appointments.AnyAsync(a => a.VeterinarianId == id &&
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)))
            return new(false, "Bekleyen veya onaylı randevular varken veteriner pasife alınamaz.");
        var hasRole = await users.IsInRoleAsync(vet.User, RoleNames.Veteriner);
        if (hasRole != input.IsActive)
        {
            var result = input.IsActive ? await users.AddToRoleAsync(vet.User, RoleNames.Veteriner)
                : await users.RemoveFromRoleAsync(vet.User, RoleNames.Veteriner);
            if (!result.Succeeded) return Failure(result);
            // Role-only changes are refreshed on each request by Identity.
            // Do not revoke a valid login merely because the work status changed.
        }
        vet.FullName = input.FullName.Trim();
        vet.Specializations = input.Specializations.Trim();
        vet.IsActive = input.IsActive;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true);
    }

    public async Task<VeterinarianOperation> DeleteAsync(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var vet = await db.Veterinarians.Include(v => v.User).SingleOrDefaultAsync(v => v.Id == id);
        if (vet == null) return new(false, "Veteriner bulunamadı.", true);
        if (await db.Appointments.AnyAsync(a => a.VeterinarianId == id))
            return new(false, "Randevu geçmişi bulunan veteriner silinemez.");
        var roles = await users.GetRolesAsync(vet.User);
        if (roles.Any(r => r != RoleNames.Veteriner) || await db.Pets.AnyAsync(p => p.OwnerId == vet.UserId))
            return new(false, "Başka role veya hayvan kaydına bağlı hesap silinemez.");
        try
        {
            db.Veterinarians.Remove(vet);
            await db.SaveChangesAsync();
            var result = await users.DeleteAsync(vet.User);
            if (!result.Succeeded) return Failure(result);
            await tx.CommitAsync();
        }
        catch (DbUpdateException) { return new(false, "Veteriner silinemedi; ilişkili kayıtları kontrol ediniz."); }
        return new(true);
    }

    private static string? Validate(VeterinarianProfileInput input) =>
        string.IsNullOrWhiteSpace(input.FullName) || input.FullName.Length > 100 ? "Geçerli bir ad soyad giriniz." :
        string.IsNullOrWhiteSpace(input.Specializations) || input.Specializations.Length > 500 ? "Geçerli uzmanlık alanı giriniz." : null;

    private static VeterinarianOperation Failure(IdentityResult result) => new(false,
        string.Join("; ", result.Errors.Select(e => e.Description)));
}
