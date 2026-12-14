using System.ComponentModel.DataAnnotations;

namespace Server.DTO.AIReviews
{
    public class CreateAIReviewDto
    {
        [Required]
        public int SubmissionId { get; set; }
        [Range(0, 100)]
        public decimal AIScore { get; set; }
        public string? FeedbackText { get; set; }
        [MaxLength(100)]
        public string? AIModelUsed { get; set; }
    }
}
