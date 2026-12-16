using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.ViewModels;

// Only explicitly public clinic information is projected for the landing page.
public record PublicService(string Name, string? Description, int DurationMinutes, decimal Price);
public record PublicVeterinarian(string FullName, string Specializations);
public record PublicHours(DayOfWeek Day, TimeOnly Start, TimeOnly End, bool Closed);
public record ClinicHomeViewModel(string Name, string? Address, string? Phone, string? Email,
    IReadOnlyList<PublicService> Services, IReadOnlyList<PublicVeterinarian> Veterinarians,
    IReadOnlyList<PublicHours> Hours);
