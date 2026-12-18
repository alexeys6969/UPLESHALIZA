namespace Server.DTO.Auth
{
    public class LoginDto
    {
        public string? Email { get; set; }
        public string? Login { get; set; }
        public string Password { get; set; } = null!;
    }
}
