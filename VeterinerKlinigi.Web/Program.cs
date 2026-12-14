using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// Database configuration
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity and role configuration
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
    options.User.RequireUniqueEmail = true;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// MVC configuration
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<VeterinerKlinigi.Web.Services.VeterinarianProfileService>();
builder.Services.AddScoped<VeterinerKlinigi.Web.Services.VeterinarianScheduleService>();
builder.Services.AddScoped<VeterinerKlinigi.Web.Services.VeterinarianDashboardService>();
builder.Services.AddScoped<Microsoft.AspNetCore.Authorization.IAuthorizationHandler,
    VeterinerKlinigi.Web.Authorization.ActiveVeterinarianHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(VeterinerKlinigi.Web.Authorization.ActiveVeterinarianRequirement.PolicyName, policy =>
        policy.RequireAuthenticatedUser()
            .RequireRole(VeterinerKlinigi.Web.Constants.RoleNames.Veteriner)
            .AddRequirements(new VeterinerKlinigi.Web.Authorization.ActiveVeterinarianRequirement()));
});

VeterinerKlinigi.Web.Authorization.AuditSecurityExtensions.AddAuditSecurity(builder.Services);

builder.Services.AddScoped<VeterinerKlinigi.Web.Services.PetService>();

builder.Services.AddScoped<VeterinerKlinigi.Web.Services.VaccinationService>();

builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddOptions<VeterinerKlinigi.Web.Services.AppointmentSettings>()
    .BindConfiguration("AppointmentSettings")
    .Validate(s => s.MaxAdvanceDays >= 1 && s.MaxAdvanceDays <= 90 && s.SlotIntervalMinutes == 15,
        "Invalid appointment settings.")
    .ValidateOnStart();
builder.Services.AddSingleton<VeterinerKlinigi.Web.Services.AppointmentClock>();
builder.Services.AddScoped<VeterinerKlinigi.Web.Services.AppointmentService>();
builder.Services.AddHostedService<VeterinerKlinigi.Web.Services.AppointmentExpiryWorker>();

// The same SDK and HTTP registration passed the disposable preflight test.
builder.Services.AddMcpServer().WithHttpTransport()
    .WithTools<VeterinerKlinigi.Web.Mcp.ClinicTools>();

var app = builder.Build();

// HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Local development MCP only. Reject browser-origin requests (including cross-origin
// cookie requests) and non-loopback hosts before routing or executing a tool.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/mcp", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Headers.CacheControl = "no-store";
        var host = context.Request.Host.Host;
        if (!app.Environment.IsDevelopment() ||
            context.Connection.RemoteIpAddress is not { } ip || !System.Net.IPAddress.IsLoopback(ip) ||
            (host != "127.0.0.1" && !string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)) ||
            context.Request.Headers.ContainsKey("Origin"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }
    await next(context);
});

app.UseHttpsRedirection();
app.UseRouting();

// Authentication and authorization
VeterinerKlinigi.Web.Authorization.AuditSecurityExtensions.UseAuditSecurityPages(app);
app.UseAuthentication();
app.UseAuthorization();

// Static assets
app.MapStaticAssets();

// Attribute-routed REST API and conventional MVC routing
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Identity Razor Pages
app.MapRazorPages()
    .WithStaticAssets();

// Initialize database and default records
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);

    if (app.Environment.IsDevelopment())
    {
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await ClinicDataSeeder.SeedAsync(context);
    }
}

// MCP authentication uses the existing ASP.NET Core Identity application cookie.
app.MapMcp("/mcp").RequireAuthorization(policy => policy.RequireAuthenticatedUser()
    .RequireRole(VeterinerKlinigi.Web.Constants.RoleNames.Uye));

app.Run();
