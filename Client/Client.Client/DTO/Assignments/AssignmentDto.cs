namespace WebClient.DTO.Assignments
{
    public class AssignmentDto
    {
        public int AssignmentId { get; set; }
        public int TeacherId { get; set; }
        public int DisciplineId { get; set; }

        public string Title { get; set; } = "";
        public string? Description { get; set; }

        public DateTime DeadlineAt { get; set; }
        public DateTime CreatedAt { get; set; }

        public int SubmissionCount { get; set; }
    }
}
