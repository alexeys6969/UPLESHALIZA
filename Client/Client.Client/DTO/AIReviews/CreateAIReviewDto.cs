namespace WebClient.DTO.AIReviews
{
    public class CreateAIReviewDto
    {
        public int SubmissionId { get; set; }
        public decimal AIScore { get; set; }
        public string? FeedbackText { get; set; }
        public string? AIModelUsed { get; set; }
    }
}