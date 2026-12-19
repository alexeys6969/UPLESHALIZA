namespace WebClient.DTO.Submissions
{
    public class SubmissionDto
    {
        public int SubmissionId { get; set; }
        public int AssignmentId { get; set; }
        public int StudentId { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public string Status { get; set; } = "NotSubmitted";
        public decimal? Grade { get; set; }
        public string? FilePath { get; set; }
        public int VersionNumber { get; set; } = 1;
        public string? TeacherComment { get; set; }
        public DateTime CreatedAt { get; set; }

        // Навигационное свойство (если бэкенд возвращает с Include)
        public List<AIReviewDto> AIReviews { get; set; } = new();
    }

    public class AIReviewDto
    {
        public int ReviewId { get; set; }
        public int SubmissionId { get; set; }
        public decimal AIScore { get; set; }
        public string? FeedbackText { get; set; }
        public string? AIModelUsed { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateSubmissionDto
    {
        public int AssignmentId { get; set; }
        public int StudentId { get; set; }
        public string? FilePath { get; set; }
    }

    public class UpdateSubmissionDto
    {
        public string Status { get; set; } = "NotSubmitted";
        public string? FilePath { get; set; }
        public string? TeacherComment { get; set; }
    }

    public class UpdateGradeDto
    {
        public decimal Grade { get; set; }
    }
}