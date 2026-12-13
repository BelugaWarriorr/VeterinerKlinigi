namespace VeterinerKlinigi.Web.Services;

// Scoped DbContext and business service per iteration; never share tracked entities across requests.
public sealed class AppointmentExpiryWorker(IServiceScopeFactory scopes, ILogger<AppointmentExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<AppointmentService>();
                var count = await service.ExpirePendingAsync(stoppingToken);
                if (count > 0) logger.LogInformation("Expired {Count} pending appointments.", count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogWarning(ex, "Appointment expiry check failed; will retry."); }
            try { await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}
