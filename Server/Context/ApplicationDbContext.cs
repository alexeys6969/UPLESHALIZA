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
        }
    }
}