using System.ComponentModel.DataAnnotations;

namespace Server.DTO.Assignments
{
    public class CreateAssignmentDto
    {
        [Required]
        public int TeacherId { get; set; }

        [Required]
        public int DisciplineId { get; set; }

        [Required]
        [MaxLength(255)]
        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        [Required]
        public DateTime DeadlineAt { get; set; }
    }
}
