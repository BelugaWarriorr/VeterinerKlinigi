using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Enums;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

[ApiController]
[Route("api/appointments")]
[Authorize(Roles = RoleNames.Uye)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AppointmentsApiController(AppointmentService appointments) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> List(
        [FromQuery, Range(1, int.MaxValue)] int? petId,
        [FromQuery, Range(1, int.MaxValue)] int? serviceId,
        [FromQuery, Range(1, int.MaxValue)] int? veterinarianId,
        [FromQuery, Range(0, 4)] int? status,
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
            return BadRequest(new { code = "INVALID_DATE_RANGE", error = "Başlangıç tarihi son tarihten sonra olamaz." });
        return Ok(await appointments.ListAsync(User, petId, serviceId, veterinarianId,
            status.HasValue ? (AppointmentStatus?)status.Value : null, from, to));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> Details([FromRoute, Range(1, int.MaxValue)] int id)
    {
        var result = await appointments.FindAsync(User, id);
        if (result is null) return NotFound();
        return Ok(result);
    }

    [HttpGet("availability", Name = "AppointmentAvailability")]
    public async Task<ActionResult<AppointmentAvailability>> Availability(
        [FromQuery, Range(1, int.MaxValue)] int petId,
        [FromQuery, Range(1, int.MaxValue)] int serviceId,
        [FromQuery, Required] DateOnly? date,
        [FromQuery, Range(1, int.MaxValue)] int? veterinarianId,
        [FromQuery, Range(1, int.MaxValue)] int? appointmentId)
    {
        if (!date.HasValue) return BadRequest(new { code = "INVALID_INPUT", error = "Tarih seçiniz." });
        var result = await appointments.GetAvailableSlotsAsync(User, petId, serviceId, date.Value, veterinarianId, appointmentId);
        if (result.Code == "NOT_FOUND") return NotFound();
        if (result.Code == "INVALID_STATUS") return Conflict(new { code = result.Code, error = result.Error });
        if (result.Code is not null) return BadRequest(new { code = result.Code, error = result.Error });
        return Ok(result);
    }
}
