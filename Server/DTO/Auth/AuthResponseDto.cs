namespace Server.DTO.Auth
{
    public class AuthResponseDto
    {
        public string Token { get; set; } = null!;
        public DateTime ExpiresAt { get; set; }
        public AuthUserDto User { get; set; } = null!;
    }
    public class AuthUserDto
    {
        public int Id { get; set; }
        public string Email { get; set; } = null!;
        public string Role { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public int? ApplicantId { get; set; }
        public int? EmployeeId { get; set; }
        public bool IsStudent { get; set; }
    }
    public class StudentProfileDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public bool IsStudent { get; set; }
        public bool LivesInDormitory { get; set; }
        public int? GroupId { get; set; }
        public string? GroupName { get; set; }
    }
}
