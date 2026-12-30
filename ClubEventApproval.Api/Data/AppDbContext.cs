using ClubEventApproval.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClubEventApproval.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<EventApplication> EventApplications => Set<EventApplication>();
    public DbSet<ApplicationReview> ApplicationReviews => Set<ApplicationReview>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(150);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.PasswordHash).IsRequired().HasMaxLength(255);
            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(u => u.ClubName).HasMaxLength(120);
            entity.Property(u => u.StudentNumber).HasMaxLength(20);
            entity.Property(u => u.Department).HasMaxLength(120);
            entity.Property(u => u.CreatedAt).IsRequired();
        });

        modelBuilder.Entity<EventApplication>(entity =>
        {
            entity.ToTable("event_applications");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ApplicationCode).IsRequired().HasMaxLength(30);
            entity.HasIndex(e => e.ApplicationCode).IsUnique();
            entity.Property(e => e.Title).IsRequired().HasMaxLength(160);
            entity.Property(e => e.ClubName).IsRequired().HasMaxLength(120);
            entity.Property(e => e.Category).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(e => e.Description).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.Venue).IsRequired().HasMaxLength(150);
            entity.Property(e => e.EstimatedBudget).HasPrecision(12, 2);
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(e => e.DecisionNote).HasMaxLength(1000);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => new { e.Venue, e.StartDateTime, e.EndDateTime });
            entity.HasIndex(e => e.ApplicantUserId);

            entity.HasOne(e => e.ApplicantUser)
                .WithMany(u => u.Applications)
                .HasForeignKey(e => e.ApplicantUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.LastReviewedByUser)
                .WithMany(u => u.ReviewedApplications)
                .HasForeignKey(e => e.LastReviewedByUserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(e => e.Reviews)
                .WithOne(r => r.EventApplication)
                .HasForeignKey(r => r.EventApplicationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ApplicationReview>(entity =>
        {
            entity.ToTable("application_reviews");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.EntryType).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(r => r.Message).IsRequired().HasMaxLength(1500);
            entity.Property(r => r.PreviousStatus).HasConversion<string>().HasMaxLength(40);
            entity.Property(r => r.NewStatus).HasConversion<string>().HasMaxLength(40);
            entity.HasIndex(r => new { r.EventApplicationId, r.CreatedAt });

            entity.HasOne(r => r.AuthorUser)
                .WithMany(u => u.Reviews)
                .HasForeignKey(r => r.AuthorUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
