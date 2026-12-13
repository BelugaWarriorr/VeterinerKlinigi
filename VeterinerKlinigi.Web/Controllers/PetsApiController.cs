using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

[ApiController]
[Route("api/pets")]
[Authorize(Roles = RoleNames.Uye)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PetsApiController(PetService pets, VaccinationService vaccinations) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PetDto>>> List() => Ok(await pets.ListAsync(User));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PetDto>> Details([FromRoute, Range(1, int.MaxValue)] int id)
    {
        var pet = await pets.FindAsync(User, id);
        if (pet is null) return NotFound();
        return Ok(pet);
    }

    [HttpGet("{id:int}/vaccinations")]
    public async Task<ActionResult<VaccinationListDto>> Vaccinations([FromRoute, Range(1, int.MaxValue)] int id)
    {
        var result = await vaccinations.ListAsync(User, id);
        if (result is null) return NotFound();
        return Ok(result);
    }
}
