using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Enums;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Services;

public record AppointmentDto(int Id, int PetId, string PetName, int ServiceId, string ServiceName,
    int VeterinarianId, string VeterinarianName, DateTime StartDateTime, DateTime EndDateTime,
    int DurationMinutes, decimal Price, AppointmentStatus Status, string? ExaminationNote)
{
    public bool CanChange => Status == AppointmentStatus.Pending;
    public string StatusText => Status switch
    {
        AppointmentStatus.Pending => "Bekliyor", AppointmentStatus.Approved => "Onaylandı",
        AppointmentStatus.Rejected => "Reddedildi", AppointmentStatus.Completed => "Tamamlandı",
        AppointmentStatus.Cancelled => "İptal Edildi", _ => "Bilinmiyor"
    };
}
public record AppointmentOperation(bool Success, string? Code = null, string? Error = null, int Id = 0)
{
    public bool Missing => Code == "NOT_FOUND";
}
public record AppointmentServiceOption(int Id, string Name, int DurationMinutes, decimal Price);
public record AppointmentVetOption(int Id, string Name, IReadOnlyList<int> ServiceIds);
public record AppointmentFormOptions(IReadOnlyList<PetDto> Pets, IReadOnlyList<AppointmentServiceOption> Services,
    IReadOnlyList<AppointmentVetOption> Veterinarians, DateOnly MinDate, DateOnly MaxDate, int SlotIntervalMinutes);
public record AppointmentSlot(int VeterinarianId, string VeterinarianName, string StartTime, string EndTime);
public record AppointmentAvailability(IReadOnlyList<AppointmentSlot> Slots, int DurationMinutes = 0, decimal Price = 0,
    string? Code = null, string? Error = null);

public partial class AppointmentService
{
    private readonly ApplicationDbContext db;
    private readonly PetService pets;
    private readonly AppointmentClock clock;
    public AppointmentService(ApplicationDbContext db, PetService pets, AppointmentClock clock)
    {
        this.db = db; this.pets = pets; this.clock = clock;
    }
    // A principal supplied by the authenticated transport is required for every member operation.
    private IQueryable<Appointment> Owned(ClaimsPrincipal actor)
    {
        var ownedPets = pets.Owned(actor);
        return db.Appointments.Where(a => ownedPets.Any(p => p.Id == a.PetId));
    }

    private IQueryable<AppointmentDto> Project(IQueryable<Appointment> query, DateTime? nextDay = null)
    {
        var tomorrow = nextDay ?? clock.Today.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return query.AsNoTracking().Select(a => new AppointmentDto(a.Id, a.PetId, a.Pet.Name,
            a.ServiceId, a.Service.Name, a.VeterinarianId, a.Veterinarian.FullName,
            a.StartDateTime, a.EndDateTime, a.DurationMinutes, a.Price,
            a.Status == AppointmentStatus.Pending && a.StartDateTime < tomorrow
                ? AppointmentStatus.Cancelled : a.Status, a.ExaminationNote));
    }
    // Apply ownership and optional LINQ filters before DTO projection and database execution.
    // Use one date boundary for filtering and presentation of logically expired bookings.
    public Task<List<AppointmentDto>> ListAsync(ClaimsPrincipal actor, int? petId = null,
        int? serviceId = null, int? veterinarianId = null, AppointmentStatus? status = null,
        DateOnly? from = null, DateOnly? to = null)
    {
        var query = Owned(actor);
        var tomorrow = clock.Today.AddDays(1).ToDateTime(TimeOnly.MinValue);
        if (petId.HasValue) query = query.Where(a => a.PetId == petId.Value);
        if (serviceId.HasValue) query = query.Where(a => a.ServiceId == serviceId.Value);
        if (veterinarianId.HasValue) query = query.Where(a => a.VeterinarianId == veterinarianId.Value);
        if (status == AppointmentStatus.Pending)
            query = query.Where(a => a.Status == AppointmentStatus.Pending && a.StartDateTime >= tomorrow);
        else if (status == AppointmentStatus.Cancelled)
            query = query.Where(a => a.Status == AppointmentStatus.Cancelled ||
                (a.Status == AppointmentStatus.Pending && a.StartDateTime < tomorrow));
        else if (status.HasValue) query = query.Where(a => a.Status == status.Value);
        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartDateTime >= start);
        }
        if (to.HasValue)
        {
            var end = to.Value.ToDateTime(TimeOnly.MaxValue);
            query = query.Where(a => a.StartDateTime <= end);
        }
        return Project(query.OrderByDescending(a => a.StartDateTime).ThenByDescending(a => a.Id), tomorrow).ToListAsync();
    }
    public Task<AppointmentDto?> FindAsync(ClaimsPrincipal actor, int id) =>
        Project(Owned(actor).Where(a => a.Id == id)).SingleOrDefaultAsync();

    public async Task<AppointmentFormOptions> FormOptionsAsync(ClaimsPrincipal actor)
    {
        var owned = await pets.ListAsync(actor);
        var services = await db.Services.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Name)
            .Select(s => new AppointmentServiceOption(s.Id, s.Name, s.DurationMinutes, s.Price)).ToListAsync();
        var vets = await db.Veterinarians.AsNoTracking().Where(v => v.IsActive).OrderBy(v => v.FullName)
            .Select(v => new { v.Id, Name = v.FullName }).ToListAsync();
        // Form options are a snapshot of active, same-clinic service assignments.
        // Availability and SaveAsync still recheck the current database independently.
        var assignments = await db.VeterinarianServices.AsNoTracking()
            .Where(a => a.Veterinarian.IsActive && a.Service.IsActive && a.Veterinarian.ClinicId == a.Service.ClinicId)
            .Select(a => new { a.VeterinarianId, a.ServiceId }).ToListAsync();
        var byVet = assignments.ToLookup(a => a.VeterinarianId, a => a.ServiceId);
        var vetOptions = vets.Select(v => new AppointmentVetOption(v.Id, v.Name, byVet[v.Id].ToArray())).ToList();
        var today = clock.Today;
        return new(owned, services, vetOptions, today.AddDays(1), today.AddDays(clock.MaxAdvanceDays), clock.SlotIntervalMinutes);
    }

    private static AppointmentOperation Fail(string code, string message) => new(false, code, message);
    private static AppointmentOperation Missing() => Fail("NOT_FOUND", "İlgili kayıt bulunamadı.");
    private static AppointmentOperation Busy() => Fail("BUSY", "Veritabanı meşgul. Lütfen yeniden deneyiniz.");
    private static AppointmentOperation InvalidStatus() => Fail("INVALID_STATUS", "Yalnızca onay süresi dolmamış bekleyen randevular değiştirilebilir.");
    private static bool IsBusy(Exception error) => error is SqliteException sql && sql.SqliteErrorCode is 5 or 6
        || error.InnerException is SqliteException inner && inner.SqliteErrorCode is 5 or 6;
    private AppointmentOperation? ValidateDate(DateOnly date, DateOnly today) =>
        date <= today ? Fail("DATE_TOO_EARLY", "Randevu en erken yarın için alınabilir.") :
        date > today.AddDays(clock.MaxAdvanceDays) ? Fail("DATE_TOO_LATE", $"En fazla {clock.MaxAdvanceDays} gün sonrasına randevu alınabilir.") : null;
    private bool ValidSlot(TimeOnly time) => time.Ticks % TimeSpan.FromMinutes(clock.SlotIntervalMinutes).Ticks == 0;
    private static bool Editable(Appointment a, DateOnly today) => a.Status == AppointmentStatus.Pending && DateOnly.FromDateTime(a.StartDateTime) > today;
    private IQueryable<Appointment> Blocking(DateOnly today, int? ignoreId = null)
    {
        var tomorrow = today.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return db.Appointments.Where(a => (!ignoreId.HasValue || a.Id != ignoreId.Value) &&
            (a.Status == AppointmentStatus.Approved || (a.Status == AppointmentStatus.Pending && a.StartDateTime >= tomorrow)));
    }
    private static bool Overlaps(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd) => aStart < bEnd && aEnd > bStart;
    private static bool Fits(DateTime start, DateTime end, ClinicWorkingHour? hours, IReadOnlyList<VeterinarianAvailability> intervals)
    {
        if (hours is null || hours.IsClosed || start.Date != end.Date || end <= start) return false;
        var a = TimeOnly.FromDateTime(start); var b = TimeOnly.FromDateTime(end);
        return a >= hours.StartTime && b <= hours.EndTime && intervals.Any(i => i.StartTime <= a && i.EndTime >= b);
    }

    // All booking transports reuse this method, including the eventual REST and MCP tools.
    public async Task<AppointmentAvailability> GetAvailableSlotsAsync(ClaimsPrincipal actor, int petId, int serviceId,
        DateOnly date, int? veterinarianId = null, int? appointmentId = null)
    {
        var ownedPets = pets.Owned(actor);
        var today = clock.Today;
        AppointmentAvailability Error(AppointmentOperation op) => new([], Code: op.Code, Error: op.Error);
        if (ValidateDate(date, today) is { } dateError) return Error(dateError);
        if (!await ownedPets.AnyAsync(p => p.Id == petId)) return Error(Missing());
        Appointment? existing = null;
        if (appointmentId.HasValue)
        {
            existing = await Owned(actor).AsNoTracking().SingleOrDefaultAsync(a => a.Id == appointmentId.Value);
            if (existing is null) return Error(Missing());
            if (!Editable(existing, today)) return Error(InvalidStatus());
        }
        var service = await db.Services.AsNoTracking().SingleOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        if (service is null) return Error(Fail("SERVICE_UNAVAILABLE", "Geçerli ve aktif bir hizmet seçiniz."));
        int duration = existing is not null && existing.ServiceId == serviceId ? existing.DurationMinutes : service.DurationMinutes;
        decimal price = existing is not null && existing.ServiceId == serviceId ? existing.Price : service.Price;
        if (duration is < 5 or > 480) return Error(Fail("INVALID_DURATION", "Hizmet süresi geçersiz."));
        var hours = await db.ClinicWorkingHours.AsNoTracking().SingleOrDefaultAsync(h => h.ClinicId == service.ClinicId && h.DayOfWeek == date.DayOfWeek);
        if (hours is null || hours.IsClosed) return new([], duration, price);
        var vets = await db.Veterinarians.AsNoTracking().Where(v => v.IsActive && v.ClinicId == service.ClinicId &&
            (!veterinarianId.HasValue || v.Id == veterinarianId.Value) && v.VeterinarianServices.Any(s => s.ServiceId == serviceId))
            .Include(v => v.Availabilities.Where(i => i.DayOfWeek == date.DayOfWeek)).OrderBy(v => v.FullName).ToListAsync();
        var ids = vets.Select(v => v.Id).ToList();
        var midnight = date.ToDateTime(TimeOnly.MinValue); var next = midnight.AddDays(1);
        var bookings = await Blocking(today, appointmentId).AsNoTracking()
            .Where(a => (ids.Contains(a.VeterinarianId) || a.PetId == petId) && a.StartDateTime < next && a.EndDateTime > midnight)
            .Select(a => new { a.VeterinarianId, a.PetId, a.StartDateTime, a.EndDateTime }).ToListAsync();
        var slots = new List<AppointmentSlot>();
        foreach (var vet in vets)
        {
            var intervals = vet.Availabilities.ToList();
            for (var minute = 0; minute < 1440; minute += clock.SlotIntervalMinutes)
            {
                var start = midnight.AddMinutes(minute); var end = start.AddMinutes(duration);
                if (!Fits(start, end, hours, intervals) || bookings.Any(a => (a.PetId == petId || a.VeterinarianId == vet.Id) &&
                    Overlaps(a.StartDateTime, a.EndDateTime, start, end))) continue;
                slots.Add(new(vet.Id, vet.FullName, start.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    end.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)));
            }
        }
        return new(slots, duration, price);
    }

    public Task<AppointmentOperation> CreateAsync(ClaimsPrincipal actor, AppointmentFormViewModel input) => SaveAsync(actor, null, input);
    public Task<AppointmentOperation> UpdateAsync(ClaimsPrincipal actor, int id, AppointmentFormViewModel input) => SaveAsync(actor, id, input);
    private async Task<AppointmentOperation> SaveAsync(ClaimsPrincipal actor, int? id, AppointmentFormViewModel input)
    {
        var ownedPets = pets.Owned(actor);
        var owned = Owned(actor);
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
            return Fail("INVALID_INPUT", string.Join(" ", errors.Select(e => e.ErrorMessage)));
        try
        {
            // SQLite's non-deferred Serializable transaction acquires the write lock before the reads.
            // Hold it across validation and insert/update, not across UI interactions.
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var today = clock.Today;
            Appointment? row = null;
            if (id.HasValue)
            {
                row = await owned.SingleOrDefaultAsync(a => a.Id == id.Value);
                if (row is null) return Missing();
                if (!Editable(row, today)) return InvalidStatus();
            }
            var date = input.Date!.Value; var time = input.StartTime!.Value;
            if (ValidateDate(date, today) is { } dateError) return dateError;
            if (!ValidSlot(time)) return Fail("INVALID_SLOT", $"Başlangıç saati {clock.SlotIntervalMinutes} dakikalık aralığa uygun olmalıdır.");
            if (!await ownedPets.AnyAsync(p => p.Id == input.PetId!.Value)) return Missing();
            var service = await db.Services.SingleOrDefaultAsync(s => s.Id == input.ServiceId!.Value && s.IsActive);
            if (service is null) return Fail("SERVICE_UNAVAILABLE", "Geçerli ve aktif bir hizmet seçiniz.");
            var vet = await db.Veterinarians.SingleOrDefaultAsync(v => v.Id == input.VeterinarianId!.Value && v.IsActive && v.ClinicId == service.ClinicId);
            if (vet is null) return Fail("VET_UNAVAILABLE", "Geçerli ve aktif bir veteriner seçiniz.");
            if (!await db.VeterinarianServices.AnyAsync(s => s.VeterinarianId == vet.Id && s.ServiceId == service.Id))
                return Fail("SERVICE_NOT_ASSIGNED", "Veteriner seçilen hizmeti vermemektedir.");
            var duration = row is not null && row.ServiceId == service.Id ? row.DurationMinutes : service.DurationMinutes;
            var price = row is not null && row.ServiceId == service.Id ? row.Price : service.Price;
            if (duration is < 5 or > 480 || price is < 0 or > 1000000)
                return Fail("INVALID_SERVICE", "Hizmetin süre veya ücret bilgisi geçersiz.");
            var start = date.ToDateTime(time); var end = start.AddMinutes(duration);
            var hours = await db.ClinicWorkingHours.SingleOrDefaultAsync(h => h.ClinicId == service.ClinicId && h.DayOfWeek == date.DayOfWeek);
            if (hours is null || hours.IsClosed || start.Date != end.Date || time < hours.StartTime || TimeOnly.FromDateTime(end) > hours.EndTime)
                return Fail("CLINIC_CLOSED", "Klinik seçilen zaman aralığında kapalıdır.");
            var intervals = await db.VeterinarianAvailabilities.Where(i => i.VeterinarianId == vet.Id && i.DayOfWeek == date.DayOfWeek).ToListAsync();
            if (!Fits(start, end, hours, intervals)) return Fail("VET_UNAVAILABLE", "Randevu süresi veterinerin tek bir müsaitlik aralığına sığmalıdır.");
            var conflicts = Blocking(today, id).Where(a => a.StartDateTime < end && a.EndDateTime > start);
            if (await conflicts.AnyAsync(a => a.VeterinarianId == vet.Id)) return Fail("VET_CONFLICT", "Seçilen saat dolmuştur.");
            if (await conflicts.AnyAsync(a => a.PetId == input.PetId!.Value)) return Fail("PET_CONFLICT", "Hayvanınızın bu zaman aralığında başka bir randevusu bulunmaktadır.");
            // A request spanning midnight must still obey the new calendar date.
            var finalToday = clock.Today;
            if (finalToday != today)
            {
                if (row is not null && !Editable(row, finalToday)) return InvalidStatus();
                if (ValidateDate(date, finalToday) is { } finalError) return finalError;
            }
            if (row is null)
            {
                row = new Appointment { Status = AppointmentStatus.Pending, CreatedAt = clock.UtcNow };
                db.Appointments.Add(row);
            }
            row.PetId = input.PetId!.Value; row.ServiceId = service.Id; row.VeterinarianId = vet.Id;
            row.StartDateTime = start; row.EndDateTime = end; row.DurationMinutes = duration; row.Price = price;
            await db.SaveChangesAsync(); await tx.CommitAsync();
            return new(true, Id: row.Id);
        }
        catch (Exception ex) when (IsBusy(ex)) { return Busy(); }
        catch (DbUpdateException) { return Fail("SAVE_FAILED", "Randevu kaydedilemedi. Lütfen bilgileri kontrol ediniz."); }
    }

    public async Task<AppointmentOperation> DeleteAsync(ClaimsPrincipal actor, int id)
    {
        var owned = Owned(actor);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var row = await owned.SingleOrDefaultAsync(a => a.Id == id);
            if (row is null) return Missing();
            if (!Editable(row, clock.Today)) return InvalidStatus();
            db.Appointments.Remove(row); await db.SaveChangesAsync(); await tx.CommitAsync();
            return new(true, Id: id);
        }
        catch (Exception ex) when (IsBusy(ex)) { return Busy(); }
        catch (DbUpdateException) { return Fail("SAVE_FAILED", "Randevu silinemedi."); }
    }

    // Called only by the internal hosted worker; no client-supplied identity or date.
    internal Task<int> ExpirePendingAsync(CancellationToken cancellationToken)
    {
        var tomorrow = clock.Today.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return db.Appointments.Where(a => a.Status == AppointmentStatus.Pending && a.StartDateTime < tomorrow)
            .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.Status, AppointmentStatus.Cancelled), cancellationToken);
    }
}
