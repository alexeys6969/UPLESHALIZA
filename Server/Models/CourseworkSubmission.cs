using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace Server.Models
{
    public class CourseworkSubmission
    {
        [Key]
        public int SubmissionId { get; set; }

        [Required]
        public int AssignmentId { get; set; }

        // Внешний id студента — навигацию Student добавим позже
        public int StudentId { get; set; }

        public DateTime? SubmittedAt { get; set; }

        [Required]
        [MaxLength(30)]
        public string Status { get; set; } = "NotSubmitted";

        [Column(TypeName = "decimal(5,2)")]
        public decimal? Grade { get; set; }

        [MaxLength(500)]
        public string? FilePath { get; set; }

        public int VersionNumber { get; set; } = 1;

        public string? TeacherComment { get; set; }

        public DateTime CreatedAt { get; set; }

        // Навигации только на свои сущности
        public virtual CourseworkAssignment Assignment { get; set; } = null!;
        public virtual ICollection<AIReview> AIReviews { get; set; } = new List<AIReview>();
    }
}

