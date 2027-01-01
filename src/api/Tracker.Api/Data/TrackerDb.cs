using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Tracker.Api.Activities;
using Tracker.Api.KeyFigures;
using Tracker.Api.People;

namespace Tracker.Api.Data;

public sealed class TrackerDb(DbContextOptions<TrackerDb> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<Person> People => Set<Person>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<Milestone> Milestones => Set<Milestone>();
    public DbSet<ActivityResult> Results => Set<ActivityResult>();
    public DbSet<KeyFigure> KeyFigures => Set<KeyFigure>();
    public DbSet<MonthlyValue> Values => Set<MonthlyValue>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Names stay readable in the database, and the order of an enum can change.
        configurationBuilder.Properties<Role>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<Workstream>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ActivityState>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<decimal>().HavePrecision(18, 4);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Person>().Property(p => p.Name).HasMaxLength(200);
        modelBuilder.Entity<Activity>(activity =>
        {
            activity.Property(a => a.Title).HasMaxLength(200);
            activity.Property(a => a.Description).HasMaxLength(4000);
            activity.Property(a => a.Version).IsRowVersion();
            activity.HasOne<Person>().WithMany().HasForeignKey(a => a.AccountableId).OnDelete(DeleteBehavior.Restrict);
            activity.HasMany(a => a.Milestones).WithOne().HasForeignKey(m => m.ActivityId);
            activity.HasMany(a => a.Results).WithOne().HasForeignKey(r => r.ActivityId);
        });
        modelBuilder.Entity<Milestone>().Property(m => m.Title).HasMaxLength(200);
        modelBuilder.Entity<ActivityResult>().Property(r => r.Text).HasMaxLength(1000);
        modelBuilder.Entity<KeyFigure>(figure =>
        {
            figure.Property(k => k.Name).HasMaxLength(200);
            figure.Property(k => k.Unit).HasMaxLength(20);
            figure.HasOne<Activity>().WithMany().HasForeignKey(k => k.ActivityId);
            figure.HasMany(k => k.Values).WithOne().HasForeignKey(v => v.KeyFigureId);
        });
        modelBuilder.Entity<MonthlyValue>(value =>
        {
            value.HasIndex(v => new { v.KeyFigureId, v.Month }).IsUnique();
            value.HasOne<Person>().WithMany().HasForeignKey(v => v.RecordedById).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
