using Microsoft.EntityFrameworkCore;
using Server.Models;

namespace Server.Context
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<CourseworkAssignment> CourseworkAssignments =>
            Set<CourseworkAssignment>();

        public DbSet<CourseworkSubmission> CourseworkSubmissions =>
            Set<CourseworkSubmission>();

        public DbSet<AIReview> AIReviews =>
            Set<AIReview>();
        public DbSet<AuditLog> AuditLogs => 
            Set<AuditLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<CourseworkAssignment>()
                .HasMany(x => x.Submissions)
                .WithOne(x => x.Assignment)
                .HasForeignKey(x => x.AssignmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CourseworkSubmission>()
                .HasMany(x => x.AIReviews)
                .WithOne(x => x.Submission)
                .HasForeignKey(x => x.SubmissionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CourseworkSubmission>()
                .HasIndex(x => new
                {
                    x.AssignmentId,
                    x.StudentId,
                    x.VersionNumber
                })
                .IsUnique();

            modelBuilder.Entity<AIReview>()
                .Property(x => x.AIScore)
                .HasPrecision(5, 2);

            modelBuilder.Entity<CourseworkSubmission>()
                .Property(x => x.Grade)
                .HasPrecision(5, 2);
            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.ToTable("AuditLogs");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Action).HasMaxLength(100).IsRequired();
                entity.Property(e => e.HttpMethod).HasMaxLength(10).IsRequired();
                entity.Property(e => e.RequestPath).HasMaxLength(500).IsRequired();
                entity.Property(e => e.RequestBody).HasMaxLength(2000);
                entity.Property(e => e.UserName).HasMaxLength(200);
                entity.Property(e => e.UserRole).HasMaxLength(50);
                entity.Property(e => e.IpAddress).HasMaxLength(100);
                entity.Property(e => e.UserAgent).HasMaxLength(500);

                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.Action);
                entity.HasIndex(e => e.CreatedAt);
            });
        }
    }
}