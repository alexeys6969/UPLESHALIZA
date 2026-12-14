using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace Server.Models
{
    public class AIReview
    {
        [Key]
        public int ReviewId { get; set; }

        [Required]
        public int SubmissionId { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal AIScore { get; set; }

        // TODO: дополнить полями, когда пришлёте полную схему AIReviews
        public string? FeedbackText { get; set; }
        public string? AIModelUsed { get; set; }
        public DateTime CreatedAt { get; set; }

        // Навигация только на свою сущность
        public virtual CourseworkSubmission Submission { get; set; } = null!;
    }
}
