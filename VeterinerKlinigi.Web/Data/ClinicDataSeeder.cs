using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Data;

public static class ClinicDataSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        // Seed only an empty clinic database. Never overwrite administrator changes.
        await using var transaction = await context.Database.BeginTransactionAsync();

        if (await context.Clinics.AnyAsync())
            return;

        var clinic = new Clinic
        {
            Name = "Pati Veteriner Kliniği",
            Address = "Sakarya, Türkiye (temsili klinik)",
            Phone = "000 000 00 00",
            Email = "iletisim@example.com"
        };

        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            var isClosed = day == DayOfWeek.Sunday;
            var isSaturday = day == DayOfWeek.Saturday;

            clinic.WorkingHours.Add(new ClinicWorkingHour
            {
                DayOfWeek = day,
                IsClosed = isClosed,
                StartTime = isClosed ? TimeOnly.MinValue : new TimeOnly(isSaturday ? 10 : 9, 0),
                EndTime = isClosed ? TimeOnly.MinValue : new TimeOnly(isSaturday ? 16 : 18, 0)
            });
        }

        clinic.Services.Add(CreateService("Genel Muayene", "Rutin sağlık kontrolü.", 30, 500m));
        clinic.Services.Add(CreateService("Aşı", "Aşı uygulaması.", 15, 350m));
        clinic.Services.Add(CreateService("Kısırlaştırma", "Kısırlaştırma işlemi.", 90, 2500m));
        clinic.Services.Add(CreateService("Diş Temizliği", "Ağız ve diş bakımı.", 60, 1000m));
        clinic.Services.Add(CreateService("Tıraş ve Bakım", "Tüy ve genel bakım.", 45, 750m));
        clinic.Services.Add(CreateService("Dermatoloji Muayenesi", "Deri ve tüy sağlığı değerlendirmesi.", 30, 800m));

        context.Clinics.Add(clinic);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static Service CreateService(string name, string description, int duration, decimal price)
    {
        return new Service
        {
            Name = name,
            Description = description,
            DurationMinutes = duration,
            Price = price,
            IsActive = true
        };
    }
}
