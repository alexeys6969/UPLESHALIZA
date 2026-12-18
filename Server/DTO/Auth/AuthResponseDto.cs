namespace Server.DTO.Auth
{
    public class AuthResponseDto
    {
        public string Token { get; set; } = null!;

        public DateTime ExpiresAt { get; set; }

        public AuthUserDto User { get; set; } = new();
    }

    public class AuthUserDto
    {
        public int Id { get; set; }

        public string Email { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public int? ApplicantId { get; set; }

        public int? EmployeeId { get; set; }

        public int? TeacherId { get; set; }

        public bool IsStudent { get; set; }
    }
}