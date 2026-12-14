using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Web.Authorization;

public static class AuditSecurityExtensions
{
    public static void AddAuditSecurity(this IServiceCollection services)
    {
        // Refresh role claims and verify security stamps on authenticated requests.
        // Password changes and deleted accounts still invalidate existing cookies.
        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.Zero);
        services.ConfigureApplicationCookie(options =>
        {
            var originalLoginRedirect = options.Events.OnRedirectToLogin;
            options.Events.OnRedirectToLogin = context =>
            {
                if (!context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) &&
                    !context.Request.Path.StartsWithSegments("/mcp", StringComparison.OrdinalIgnoreCase))
                    return originalLoginRedirect(context);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.Headers.CacheControl = "no-store";
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.Headers.CacheControl = "no-store";
                return Task.CompletedTask;
            };
        });
    }

    public static void UseAuditSecurityPages(this WebApplication app)
    {
        // Serve a 403 at the requested URL; never re-execute a protected action.
        // Non-GET requests and API/MCP clients retain plain HTTP status semantics.
        app.UseStatusCodePages(async context =>
        {
            var http = context.HttpContext;
            if (http.Response.StatusCode != StatusCodes.Status403Forbidden ||
                !HttpMethods.IsGet(http.Request.Method) ||
                http.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) ||
                http.Request.Path.StartsWithSegments("/mcp", StringComparison.OrdinalIgnoreCase)) return;
            var accept = http.Request.Headers.Accept.ToString();
            if (accept.Length > 0 && !accept.Contains("text/html", StringComparison.OrdinalIgnoreCase) &&
                !accept.Contains("*/*", StringComparison.Ordinal)) return;
            http.Response.Headers.CacheControl = "no-store";
            http.Response.ContentType = "text/html; charset=utf-8";
            await http.Response.WriteAsync("""
                <!doctype html>
                <html lang="tr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
                <title>Erişim reddedildi - Pati Veteriner Kliniği</title>
                <style>body{margin:0;font-family:system-ui,sans-serif;background:#f8f9fa;color:#212529}main{max-width:36rem;margin:12vh auto;padding:2rem;background:white;border:1px solid #dee2e6;border-radius:12px;text-align:center}small{color:#666}h1{font-size:2rem}p{line-height:1.6}a{display:inline-block;padding:.7rem 1rem;margin:.3rem;text-decoration:none;border:1px solid #0d6efd;border-radius:6px;color:#0d6efd}a:first-of-type{background:#0d6efd;color:white}@media(max-width:600px){main{margin:2rem 1rem}}</style>
                </head><body><main id="access-denied-403"><small>403 — Pati Veteriner Kliniği</small>
                <h1>Erişim reddedildi</h1><p>Bu sayfaya erişmek için gerekli yetkiye sahip değilsiniz. Yetkileriniz güncellendiyse tekrar deneyebilirsiniz.</p>
                <a href="">Tekrar dene</a><a href="/">Ana sayfaya dön</a></main></body></html>
                """);
        });
    }
}
