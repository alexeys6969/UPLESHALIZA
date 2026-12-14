using System.ComponentModel.DataAnnotations;

namespace Server.DTO.Submissions
{
    public class UpdateGradeDto
    {
        [Required]
        [Range(0, 100)]
        public decimal Grade { get; set; }
    }
}
