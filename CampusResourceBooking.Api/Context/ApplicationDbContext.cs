using CampusResourceBooking.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusResourceBooking.Api.Context
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Resource> Resources => Set<Resource>();

        public DbSet<Booking> Bookings => Set<Booking>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
            configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity tables (AspNetUsers, AspNetRoles...) are configured by the base class
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.FullName).IsRequired().HasMaxLength(200);
            });

            builder.Entity<Resource>(entity =>
            {
                entity.Property(r => r.Name).IsRequired().HasMaxLength(150);
                entity.Property(r => r.Description).HasMaxLength(2000);
                entity.Property(r => r.Category).IsRequired().HasMaxLength(80);
                entity.Property(r => r.Location).IsRequired().HasMaxLength(150);
                entity.Property(r => r.ImageUrl).HasMaxLength(500);

                // Optimistic concurrency for approvals (see Resource.ApprovalVersion)
                entity.Property(r => r.ApprovalVersion).IsConcurrencyToken();

                entity.HasIndex(r => r.Name);
                entity.HasIndex(r => r.Category);
            });

            builder.Entity<Booking>(entity =>
            {
                entity.Property(b => b.UserId).IsRequired().HasMaxLength(450);
                entity.Property(b => b.UserEmail).IsRequired().HasMaxLength(256);
                entity.Property(b => b.UserFullName).HasMaxLength(200);
                entity.Property(b => b.Notes).HasMaxLength(500);
                entity.Property(b => b.ReviewedBy).HasMaxLength(256);
                entity.Property(b => b.RejectionReason).HasMaxLength(500);

                // Stored as text ("Pending", "Approved"...) so the table is readable in SSMS
                entity.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);

                entity.HasOne(b => b.Resource)
                      .WithMany(r => r.Bookings)
                      .HasForeignKey(b => b.ResourceId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Speeds up the overlap check
                entity.HasIndex(b => new { b.ResourceId, b.StartTime, b.EndTime });
                entity.HasIndex(b => b.UserId);
            });
        }
    }
}
