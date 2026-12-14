using System.ComponentModel.DataAnnotations;

namespace Server.DTO.Submissions
{
    public class UpdateSubmissionDto
    {
        [Required]
        [MaxLength(30)]
        public string Status { get; set; } = null!;

        [MaxLength(500)]
        public string? FilePath { get; set; }

        public string? TeacherComment { get; set; }
    }
}
