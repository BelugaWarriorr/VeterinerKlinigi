using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;

namespace VeterinerKlinigi.Web.Services;

public record DashboardServiceItem(string Name, int DurationMinutes, decimal Price, bool IsActive);
public record DashboardInterval(DayOfWeek Day, TimeOnly Start, TimeOnly End);
public record VeterinarianDashboardDto(string FullName, string Email, string Specializations,
    string ClinicName, List<DashboardServiceItem> Services, List<DashboardInterval> Intervals);

public class VeterinarianDashboardService(ApplicationDbContext db)
{
    // Caller supplies the authenticated user's ID, never a veterinarian ID from a URL.
    public async Task<VeterinarianDashboardDto?> FindOwnAsync(string userId)
    {
        var vet = await db.Veterinarians.AsNoTracking()
            .Include(v => v.User).Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices).ThenInclude(x => x.Service)
            .Include(v => v.Availabilities)
            .SingleOrDefaultAsync(v => v.UserId == userId && v.IsActive);
        if (vet is null) return null;
        return new(vet.FullName, vet.User.Email ?? "", vet.Specializations, vet.Clinic.Name,
            vet.VeterinarianServices.OrderBy(x => x.Service.Name)
                .Select(x => new DashboardServiceItem(x.Service.Name, x.Service.DurationMinutes,
                    x.Service.Price, x.Service.IsActive)).ToList(),
            vet.Availabilities.OrderBy(x => ((int)x.DayOfWeek + 6) % 7).ThenBy(x => x.StartTime)
                .Select(x => new DashboardInterval(x.DayOfWeek, x.StartTime, x.EndTime)).ToList());
    }
}
