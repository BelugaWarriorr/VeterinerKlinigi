using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Services;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Mcp;

[McpServerToolType]
public class ClinicTools(PetService pets, VaccinationService vaccinations, AppointmentService appointments)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static string Json(object value) => JsonSerializer.Serialize(value, JsonOptions);
    // The SDK injects the authenticated principal; it is not an exposed tool argument.
    private static ClaimsPrincipal RequireMember(ClaimsPrincipal? user) =>
        user?.Identity?.IsAuthenticated == true && user.IsInRole(RoleNames.Uye)
            ? user : throw new UnauthorizedAccessException();
    private static string InvalidInput() => Json(new { success = false, code = "INVALID_INPUT", error = "Geçerli kimlik, tarih (yyyy-MM-dd) ve saat (HH:mm) giriniz." });

    [McpServerTool(Name = "hayvanlarim"), Description("Giriş yapan üyenin kendi hayvanlarını listeler; kayıt değiştirmez.")]
    public async Task<string> MyPets(ClaimsPrincipal? user) =>
        Json(await pets.ListAsync(RequireMember(user)));

    [McpServerTool(Name = "asi_takvimi"), Description("Üyenin kendi hayvanının aşı geçmişini ve sonraki doz tarihlerini getirir.")]
    public async Task<string> VaccinationCalendar(ClaimsPrincipal? user, [Description("Hayvanın sistemdeki ID değeri")] int petId)
    {
        var actor = RequireMember(user);
        var result = await vaccinations.ListAsync(actor, petId);
        return result is null ? Json(new { found = false }) : Json(new { found = true, data = result });
    }

    [McpServerTool(Name = "uygun_saatler"), Description("Üyenin hayvanı ve hizmet için belirtilen tarihteki uygun veterinerleri ve saatleri listeler. Randevu oluşturmaz.")]
    public async Task<string> AvailableSlots(ClaimsPrincipal? user, int petId, int serviceId,
        [Description("Türkiye tarihine göre yyyy-MM-dd biçiminde tarih")] string date,
        [Description("İsteğe bağlı veteriner ID; boş ise tüm uygun veterinerler")] int? veterinarianId = null)
    {
        var actor = RequireMember(user);
        if (petId <= 0 || serviceId <= 0 || veterinarianId is <= 0 ||
            !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            return InvalidInput();
        return Json(await appointments.GetAvailableSlotsAsync(actor, petId, serviceId, day, veterinarianId));
    }

    [McpServerTool(Name = "randevu_olustur"), Description("VERİ YAZAR: Kullanıcının açık talebiyle, kendi hayvanı için bekleyen randevu oluşturur. Önce uygun_saatler ile sorgulanabilir; kaydetmeden önce uygunluk yeniden kontrol edilir. Ücret ve süre sunucudan alınır.")]
    public async Task<string> CreateAppointment(ClaimsPrincipal? user, int petId, int serviceId, int veterinarianId,
        [Description("yyyy-MM-dd biçiminde Türkiye tarihi")] string date,
        [Description("HH:mm biçiminde, 15 dakikalık aralığa uygun başlangıç saati")] string startTime)
    {
        var actor = RequireMember(user);
        if (petId <= 0 || serviceId <= 0 || veterinarianId <= 0 ||
            !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ||
            !TimeOnly.TryParseExact(startTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return InvalidInput();
        var result = await appointments.CreateAsync(actor, new AppointmentFormViewModel
        {
            PetId = petId, ServiceId = serviceId, VeterinarianId = veterinarianId, Date = day, StartTime = time
        });
        // All ownership, calendar, interval, overlap and transaction rules are in AppointmentService.
        return Json(new { result.Success, result.Code, result.Error, result.Id, status = result.Success ? "Pending" : null });
    }
}
