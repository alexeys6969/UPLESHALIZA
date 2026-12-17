using System.ComponentModel.DataAnnotations;

namespace Server.Models
{
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }

        public int? UserId { get; set; }

        [MaxLength(200)]
        public string? UserName { get; set; }

        [MaxLength(50)]
        public string? UserRole { get; set; }

        [Required]
        [MaxLength(100)]
        public string Action { get; set; } = null!;

        [Required]
        [MaxLength(10)]
        public string HttpMethod { get; set; } = null!;

        [Required]
        [MaxLength(500)]
        public string RequestPath { get; set; } = null!;

        [MaxLength(2000)]
        public string? RequestBody { get; set; }

        public int? StatusCode { get; set; }

        [MaxLength(100)]
        public string? IpAddress { get; set; }

        [MaxLength(500)]
        public string? UserAgent { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}