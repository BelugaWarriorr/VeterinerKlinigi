using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Enums;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

public record AppointmentStaffPage(AppointmentDto Appointment, bool CanDecide, bool CanCancel,
    bool CanComplete, bool CanSaveNote, bool CanDelete);
public record PetExaminationHistory(PetDto Pet, IReadOnlyList<AppointmentDto> Appointments);

public partial class AppointmentService
{
    private enum StaffAction { Approve, Reject, Cancel, Complete, Note, Delete }
    private static AppointmentOperation Denied() => Fail("FORBIDDEN", "Bu işlem için yetkiniz yok.");
    private static AppointmentOperation WrongState() => Fail("INVALID_STATUS", "Randevunun mevcut durumunda bu işlem yapılamaz.");
    private static AppointmentOperation Expired() => Fail("APPROVAL_EXPIRED", "Randevunun onay süresi dolmuştur.");
    private static bool IsAdmin(ClaimsPrincipal actor) => actor.Identity?.IsAuthenticated == true && actor.IsInRole(RoleNames.Admin);

    // Scope is derived from the authenticated principal and current active veterinarian profile.
    // No veterinarian ID or owner ID supplied by the caller is trusted.
    private async Task<IQueryable<Appointment>?> StaffScopeAsync(ClaimsPrincipal actor)
    {
        if (IsAdmin(actor)) return db.Appointments;
        if (actor.Identity?.IsAuthenticated != true || !actor.IsInRole(RoleNames.Veteriner)) return null;
        var userId = actor.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return null;
        var vetId = await db.Veterinarians.AsNoTracking().Where(v => v.UserId == userId && v.IsActive)
            .Select(v => (int?)v.Id).SingleOrDefaultAsync();
        return vetId.HasValue ? db.Appointments.Where(a => a.VeterinarianId == vetId.Value) : null;
    }

    public async Task<List<AppointmentDto>?> StaffListAsync(ClaimsPrincipal actor)
    {
        var scope = await StaffScopeAsync(actor);
        return scope is null ? null : await Project(scope.OrderByDescending(a => a.StartDateTime).ThenByDescending(a => a.Id)).ToListAsync();
    }

    public async Task<AppointmentStaffPage?> StaffFindAsync(ClaimsPrincipal actor, int id)
    {
        var scope = await StaffScopeAsync(actor);
        if (scope is null) return null;
        var item = await Project(scope.Where(a => a.Id == id)).SingleOrDefaultAsync();
        if (item is null) return null;
        var admin = IsAdmin(actor);
        var now = clock.Now;
        var pending = item.Status == AppointmentStatus.Pending && item.StartDateTime.Date > now.Date;
        var approved = item.Status == AppointmentStatus.Approved;
        return new(item, pending, admin && (pending || approved),
            !admin && approved && item.EndDateTime <= now,
            !admin && item.Status == AppointmentStatus.Completed,
            admin && item.Status is AppointmentStatus.Rejected or AppointmentStatus.Cancelled);
    }

    public async Task<PetExaminationHistory?> PetHistoryAsync(ClaimsPrincipal actor, int petId)
    {
        var pet = await pets.FindAsync(actor, petId);
        if (pet is null) return null;
        var list = await Project(Owned(actor).Where(a => a.PetId == petId && a.Status == AppointmentStatus.Completed)
            .OrderByDescending(a => a.StartDateTime).ThenByDescending(a => a.Id)).ToListAsync();
        return new(pet, list);
    }

    public Task<AppointmentOperation> ApproveAsync(ClaimsPrincipal actor, int id) => ChangeStaffAsync(actor, id, StaffAction.Approve);
    public Task<AppointmentOperation> RejectAsync(ClaimsPrincipal actor, int id) => ChangeStaffAsync(actor, id, StaffAction.Reject);
    public Task<AppointmentOperation> CancelStaffAsync(ClaimsPrincipal actor, int id) => ChangeStaffAsync(actor, id, StaffAction.Cancel);
    public Task<AppointmentOperation> CompleteAsync(ClaimsPrincipal actor, int id, string? note) => ChangeStaffAsync(actor, id, StaffAction.Complete, note);
    public Task<AppointmentOperation> SaveExaminationNoteAsync(ClaimsPrincipal actor, int id, string? note) => ChangeStaffAsync(actor, id, StaffAction.Note, note);
    public Task<AppointmentOperation> DeleteClosedAsync(ClaimsPrincipal actor, int id) => ChangeStaffAsync(actor, id, StaffAction.Delete);

    private async Task<AppointmentOperation> ChangeStaffAsync(ClaimsPrincipal actor, int id, StaffAction action, string? note = null)
    {
        // All state changes use the same SQLite write transaction as member edits. The expiry
        // worker's conditional UPDATE cannot overwrite an approved record after this commits.
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var scope = await StaffScopeAsync(actor);
            if (scope is null) return Denied();
            var admin = IsAdmin(actor);
            if ((action is StaffAction.Cancel or StaffAction.Delete) && !admin) return Denied();
            if ((action is StaffAction.Complete or StaffAction.Note) && admin) return Denied();
            var row = await scope.SingleOrDefaultAsync(a => a.Id == id);
            if (row is null) return Missing();
            // Time is read after the transaction lock and ownership query, just before changing state.
            var now = clock.Now;
            if (row.Status == AppointmentStatus.Pending && row.StartDateTime.Date <= now.Date) return Expired();
            if (action is StaffAction.Complete or StaffAction.Note)
            {
                if (note is { Length: > 4000 }) return Fail("INVALID_NOTE", "Muayene notu en fazla 4000 karakter olabilir.");
                note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
                if (action == StaffAction.Note && note is null) return Fail("INVALID_NOTE", "Muayene notu boş olamaz.");
            }
            switch (action)
            {
                case StaffAction.Approve:
                case StaffAction.Reject:
                    if (row.Status != AppointmentStatus.Pending) return WrongState();
                    row.Status = action == StaffAction.Approve ? AppointmentStatus.Approved : AppointmentStatus.Rejected;
                    break;
                case StaffAction.Cancel:
                    // Admin can resolve overdue approved/no-show records without deleting history.
                    if (row.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved)) return WrongState();
                    row.Status = AppointmentStatus.Cancelled;
                    break;
                case StaffAction.Complete:
                    if (row.Status != AppointmentStatus.Approved) return WrongState();
                    if (row.EndDateTime > now) return Fail("TOO_EARLY", "Muayene ancak randevu süresi sona erdikten sonra tamamlanabilir.");
                    row.Status = AppointmentStatus.Completed;
                    row.ExaminationNote = note;
                    break;
                case StaffAction.Note:
                    if (row.Status != AppointmentStatus.Completed) return WrongState();
                    row.ExaminationNote = note;
                    break;
                case StaffAction.Delete:
                    if (row.Status is not (AppointmentStatus.Rejected or AppointmentStatus.Cancelled)) return WrongState();
                    db.Appointments.Remove(row);
                    break;
            }
            await db.SaveChangesAsync(); await tx.CommitAsync();
            return new(true, Id: id);
        }
        catch (Exception ex) when (IsBusy(ex)) { return Busy(); }
        catch (DbUpdateException) { return Fail("SAVE_FAILED", "Randevu işlemi kaydedilemedi."); }
    }

    public async Task<AppointmentOperation> CancelMemberAsync(ClaimsPrincipal actor, int id)
    {
        var owned = Owned(actor);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var row = await owned.SingleOrDefaultAsync(a => a.Id == id);
            if (row is null) return Missing();
            if (row.Status != AppointmentStatus.Approved || row.StartDateTime <= clock.Now)
                return Fail("INVALID_STATUS", "Yalnızca henüz başlamamış onaylı randevular iptal edilebilir.");
            row.Status = AppointmentStatus.Cancelled;
            await db.SaveChangesAsync(); await tx.CommitAsync();
            return new(true, Id: id);
        }
        catch (Exception ex) when (IsBusy(ex)) { return Busy(); }
        catch (DbUpdateException) { return Fail("SAVE_FAILED", "Randevu iptal edilemedi."); }
    }
}
