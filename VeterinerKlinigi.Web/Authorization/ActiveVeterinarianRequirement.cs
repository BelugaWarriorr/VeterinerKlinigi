using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Constants;
using VeterinerKlinigi.Web.Data;

namespace VeterinerKlinigi.Web.Authorization;

public sealed class ActiveVeterinarianRequirement : IAuthorizationRequirement
{
    public const string PolicyName = "ActiveVeterinarian";
}

// Recheck the database on every protected request, even with an old role cookie.
public sealed class ActiveVeterinarianHandler(ApplicationDbContext db, UserManager<IdentityUser> users)
    : AuthorizationHandler<ActiveVeterinarianRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context,
        ActiveVeterinarianRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true) return;
        var userId = users.GetUserId(context.User);
        if (string.IsNullOrEmpty(userId)) return;
        var active = await db.Veterinarians.AsNoTracking().AnyAsync(v => v.UserId == userId && v.IsActive);
        var hasRole = active && await (from membership in db.UserRoles
                                      join role in db.Roles on membership.RoleId equals role.Id
                                      where membership.UserId == userId && role.Name == RoleNames.Veteriner
                                      select membership).AnyAsync();
        if (hasRole) context.Succeed(requirement);
    }
}
