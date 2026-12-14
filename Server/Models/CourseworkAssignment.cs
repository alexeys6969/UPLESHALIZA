using System.ComponentModel.DataAnnotations;

namespace Server.Models
{
    public class CourseworkAssignment
    {
        [Key]
        public int AssignmentId { get; set; }

        // Внешние id — навигации на Teacher/Discipline добавим позже
        public int TeacherId { get; set; }
        public int DisciplineId { get; set; }

        [Required]
        [MaxLength(255)]
        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        [Required]
        public DateTime DeadlineAt { get; set; }

        public DateTime CreatedAt { get; set; }

        // Навигация только на свою сущность
        public virtual ICollection<CourseworkSubmission> Submissions { get; set; } = new List<CourseworkSubmission>();
    }
}

