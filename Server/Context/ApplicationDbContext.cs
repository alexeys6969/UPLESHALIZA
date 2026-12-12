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

        public DbSet<CourseworkAssignment> CourseworkAssignments { get; set; }
        public DbSet<CourseworkSubmission> CourseworkSubmissions { get; set; }
        public DbSet<AIReview> AIReviews { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // --- CourseworkAssignments ---
            modelBuilder.Entity<CourseworkAssignment>(entity =>
            {
                entity.ToTable("CourseworkAssignments");
                entity.HasKey(e => e.AssignmentId);

                entity.Property(e => e.Title).HasMaxLength(255).IsRequired();
                entity.Property(e => e.Description).HasColumnType("TEXT");
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            });

            // --- CourseworkSubmissions ---
            modelBuilder.Entity<CourseworkSubmission>(entity =>
            {
                entity.ToTable("CourseworkSubmissions");
                entity.HasKey(e => e.SubmissionId);

                entity.Property(e => e.Status).HasMaxLength(30).IsRequired().HasDefaultValue("NotSubmitted");
                entity.Property(e => e.Grade).HasColumnType("decimal(5,2)");
                entity.Property(e => e.FilePath).HasMaxLength(500);
                entity.Property(e => e.VersionNumber).HasDefaultValue(1);
                entity.Property(e => e.TeacherComment).HasColumnType("TEXT");
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

                entity.HasIndex(e => new { e.AssignmentId, e.StudentId, e.VersionNumber })
                      .IsUnique();

                entity.HasIndex(e => e.StudentId);
                entity.HasIndex(e => e.Status);

                entity.HasOne(e => e.Assignment)
                      .WithMany(a => a.Submissions)
                      .HasForeignKey(e => e.AssignmentId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // --- AIReviews ---
            modelBuilder.Entity<AIReview>(entity =>
            {
                entity.ToTable("AIReviews");
                entity.HasKey(e => e.ReviewId);

                entity.Property(e => e.AIScore).HasColumnType("decimal(5,2)");
                entity.Property(e => e.FeedbackText).HasColumnType("TEXT");
                entity.Property(e => e.AIModelUsed).HasMaxLength(100);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

                entity.HasOne(e => e.Submission)
                      .WithMany(s => s.AIReviews)
                      .HasForeignKey(e => e.SubmissionId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}