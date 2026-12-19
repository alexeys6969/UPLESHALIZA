using System.ComponentModel.DataAnnotations;

namespace Server.DTO.Submissions
{
    public class CreateSubmissionDto
    {
        [Required]
        public int AssignmentId { get; set; }

        [Required]
        public int StudentId { get; set; }

        [MaxLength(500)]
        public string? FilePath { get; set; }
        public IFormFile? File { get; set; }
    }
}
