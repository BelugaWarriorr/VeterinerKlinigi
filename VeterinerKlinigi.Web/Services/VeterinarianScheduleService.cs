using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Enums;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Services;

// Administrative operations. Callers must enforce Admin authorization.
public class VeterinarianScheduleService(ApplicationDbContext db)
{
    public async Task<VeterinarianScheduleViewModel?> FindAsync(int id)
    {
        var vet = await db.Veterinarians.AsNoTracking().SingleOrDefaultAsync(v => v.Id == id);
        if (vet is null) return null;
        var selected = await db.VeterinarianServices.Where(x => x.VeterinarianId == id).Select(x => x.ServiceId).ToListAsync();
        var services = await db.Services.AsNoTracking().Where(s => s.ClinicId == vet.ClinicId)
            .OrderBy(s => s.Name).ToListAsync();
        var intervals = await db.VeterinarianAvailabilities.AsNoTracking().Where(x => x.VeterinarianId == id).ToListAsync();
        return new(id, vet.FullName, services.Select(s => new ScheduleServiceOption(s.Id, s.Name, s.IsActive, selected.Contains(s.Id))).ToList(),
            intervals.OrderBy(x => ((int)x.DayOfWeek + 6) % 7).ThenBy(x => x.StartTime)
                .Select(x => new ScheduleInterval(x.Id, x.DayOfWeek, x.StartTime, x.EndTime)).ToList());
    }

    public async Task<VeterinarianOperation> SetServicesAsync(int id, IReadOnlyCollection<int> serviceIds)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var vet = await db.Veterinarians.SingleOrDefaultAsync(v => v.Id == id);
        if (vet is null) return Missing();
        var requested = serviceIds.Distinct().ToHashSet();
        var current = await db.VeterinarianServices.Where(x => x.VeterinarianId == id).ToListAsync();
        var existing = current.Select(x => x.ServiceId).ToHashSet();
        var valid = requested.Count == 0 ? new List<Service>() : await db.Services.Where(x => x.ClinicId == vet.ClinicId && requested.Contains(x.Id)).ToListAsync();
        if (valid.Count != requested.Count || valid.Any(x => !x.IsActive && !existing.Contains(x.Id)))
            return new(false, "Geçersiz veya pasif hizmet atanamaz.");
        var removed = existing.Except(requested).ToList();
        if (removed.Count > 0 && await OpenAppointments(id).AnyAsync(a => removed.Contains(a.ServiceId)))
            return new(false, "Bekleyen veya onaylı randevuya bağlı hizmet kaldırılamaz.");
        db.VeterinarianServices.RemoveRange(current.Where(x => removed.Contains(x.ServiceId)));
        foreach (var serviceId in requested.Except(existing))
            db.VeterinarianServices.Add(new VeterinarianService { VeterinarianId = id, ServiceId = serviceId });
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return new(true);
    }

    public async Task<VeterinarianOperation> SaveIntervalAsync(int id, int? intervalId, DayOfWeek? day, TimeOnly? start, TimeOnly? end)
    {
        if (!day.HasValue || !Enum.IsDefined(day.Value) || !start.HasValue || !end.HasValue || start.Value >= end.Value)
            return new(false, "Geçerli gün ve zaman aralığı giriniz; bitiş başlangıçtan sonra olmalıdır.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var vet = await db.Veterinarians.SingleOrDefaultAsync(v => v.Id == id);
        if (vet is null) return Missing();
        var intervals = await db.VeterinarianAvailabilities.Where(x => x.VeterinarianId == id).ToListAsync();
        var item = intervalId.HasValue ? intervals.SingleOrDefault(x => x.Id == intervalId.Value) : null;
        if (intervalId.HasValue && item is null) return Missing();
        var hours = await db.ClinicWorkingHours.SingleOrDefaultAsync(x => x.ClinicId == vet.ClinicId && x.DayOfWeek == day.Value);
        if (hours is null || hours.IsClosed || start.Value < hours.StartTime || end.Value > hours.EndTime)
            return new(false, "Müsaitlik klinik çalışma saatleri içinde olmalıdır; kapalı gün seçilemez.");
        var others = intervals.Where(x => x.Id != intervalId).ToList();
        if (others.Any(x => x.DayOfWeek == day.Value && x.StartTime < end.Value && x.EndTime > start.Value))
            return new(false, "Müsaitlik mevcut bir zaman aralığıyla çakışıyor.");
        var proposed = others.Select(ToInterval).Append(new ScheduleInterval(intervalId ?? 0, day.Value, start.Value, end.Value)).ToList();
        if (!await CoversAppointmentsAsync(id, proposed)) return new(false, "Değişiklik bekleyen veya onaylı randevuyla çelişiyor.");
        if (item is null) { item = new VeterinarianAvailability { VeterinarianId = id }; db.VeterinarianAvailabilities.Add(item); }
        item.DayOfWeek = day.Value; item.StartTime = start.Value; item.EndTime = end.Value;
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return new(true);
    }

    public async Task<VeterinarianOperation> DeleteIntervalAsync(int id, int intervalId)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var intervals = await db.VeterinarianAvailabilities.Where(x => x.VeterinarianId == id).ToListAsync();
        var item = intervals.SingleOrDefault(x => x.Id == intervalId);
        if (item is null) return Missing();
        if (!await CoversAppointmentsAsync(id, intervals.Where(x => x.Id != intervalId).Select(ToInterval).ToList()))
            return new(false, "Bekleyen veya onaylı randevuya bağlı müsaitlik silinemez.");
        db.VeterinarianAvailabilities.Remove(item);
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return new(true);
    }

    // Called inside the clinic-hours update transaction, before saving.
    public async Task<string?> ValidateClinicHoursAsync(int clinicId, ClinicWorkingHoursViewModel model)
    {
        var intervals = await db.VeterinarianAvailabilities.AsNoTracking().Where(x => x.Veterinarian.ClinicId == clinicId).ToListAsync();
        foreach (var interval in intervals)
        {
            var day = model.Days.Single(x => x.DayOfWeek == interval.DayOfWeek);
            if (day.IsClosed || !day.StartTime.HasValue || !day.EndTime.HasValue || interval.StartTime < day.StartTime.Value || interval.EndTime > day.EndTime.Value)
                return "Yeni klinik saatleri mevcut veteriner müsaitlikleriyle çelişiyor. Önce müsaitlikleri düzenleyiniz.";
        }
        var bookings = await db.Appointments.AsNoTracking().Where(a => a.Veterinarian.ClinicId == clinicId &&
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved)).ToListAsync();
        foreach (var a in bookings)
        {
            var day = model.Days.Single(x => x.DayOfWeek == a.StartDateTime.DayOfWeek);
            if (day.IsClosed || !day.StartTime.HasValue || !day.EndTime.HasValue || a.StartDateTime.Date != a.EndDateTime.Date ||
                TimeOnly.FromDateTime(a.StartDateTime) < day.StartTime.Value || TimeOnly.FromDateTime(a.EndDateTime) > day.EndTime.Value)
                return "Yeni klinik saatleri bekleyen veya onaylı randevularla çelişiyor.";
        }
        return null;
    }

    private IQueryable<Appointment> OpenAppointments(int id) => db.Appointments.Where(a => a.VeterinarianId == id &&
        (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));
    private async Task<bool> CoversAppointmentsAsync(int id, List<ScheduleInterval> proposed)
    {
        var bookings = await OpenAppointments(id).AsNoTracking().ToListAsync();
        return bookings.All(a => a.StartDateTime.Date == a.EndDateTime.Date && proposed.Any(x => x.DayOfWeek == a.StartDateTime.DayOfWeek &&
            x.StartTime <= TimeOnly.FromDateTime(a.StartDateTime) && x.EndTime >= TimeOnly.FromDateTime(a.EndDateTime)));
    }
    private static ScheduleInterval ToInterval(VeterinarianAvailability x) => new(x.Id, x.DayOfWeek, x.StartTime, x.EndTime);
    private static VeterinarianOperation Missing() => new(false, "Veteriner veya müsaitlik bulunamadı.", true);
}
