namespace WebClient.DTO.Assignments
{
    public class UpdateAssignmentDto
    {
        public int TeacherId { get; set; }
        public int DisciplineId { get; set; }
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public DateTime DeadlineAt { get; set; }
    }
}