using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext(options)
{
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ClinicWorkingHour>(entity =>
        {
            entity.HasOne(x => x.Clinic)
                .WithMany(x => x.WorkingHours)
                .HasForeignKey(x => x.ClinicId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.ClinicId, x.DayOfWeek })
                .IsUnique();
        });

        builder.Entity<Service>(entity =>
        {
            entity.HasOne(x => x.Clinic)
                .WithMany(x => x.Services)
                .HasForeignKey(x => x.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.ClinicId, x.Name });
        });

        builder.Entity<Veterinarian>(entity =>
        {
            entity.HasOne(x => x.Clinic)
                .WithMany(x => x.Veterinarians)
                .HasForeignKey(x => x.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.User)
                .WithOne()
                .HasForeignKey<Veterinarian>(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VeterinarianService>(entity =>
        {
            entity.HasKey(x => new { x.VeterinarianId, x.ServiceId });

            entity.HasOne(x => x.Veterinarian)
                .WithMany(x => x.VeterinarianServices)
                .HasForeignKey(x => x.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Service)
                .WithMany(x => x.VeterinarianServices)
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VeterinarianAvailability>(entity =>
        {
            entity.HasOne(x => x.Veterinarian)
                .WithMany(x => x.Availabilities)
                .HasForeignKey(x => x.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new
            {
                x.VeterinarianId,
                x.DayOfWeek,
                x.StartTime,
                x.EndTime
            }).IsUnique();
        });

        builder.Entity<Pet>(entity =>
        {
            entity.HasOne(x => x.Owner)
                .WithMany()
                .HasForeignKey(x => x.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Vaccination>(entity =>
        {
            entity.HasOne(x => x.Pet)
                .WithMany(x => x.Vaccinations)
                .HasForeignKey(x => x.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.PetId, x.VaccinationDate });
        });

        builder.Entity<Appointment>(entity =>
        {
            entity.HasOne(x => x.Pet)
                .WithMany(x => x.Appointments)
                .HasForeignKey(x => x.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Veterinarian)
                .WithMany(x => x.Appointments)
                .HasForeignKey(x => x.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Service)
                .WithMany(x => x.Appointments)
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.VeterinarianId,
                x.StartDateTime,
                x.EndDateTime
            });

            entity.HasIndex(x => new
            {
                x.PetId,
                x.StartDateTime,
                x.EndDateTime
            });
        });
    }
}
