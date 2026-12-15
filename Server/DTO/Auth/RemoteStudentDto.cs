using System.Text.Json.Serialization;

namespace Server.DTO.Auth
{
    public class RemoteStudentDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("userId")]
        public int UserId { get; set; }

        [JsonPropertyName("fullName")]
        public string FullName { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("phone")]
        public string? Phone { get; set; }

        [JsonPropertyName("isStudent")]
        public bool IsStudent { get; set; }

        [JsonPropertyName("livesInDormitory")]
        public bool LivesInDormitory { get; set; }

        [JsonPropertyName("groupId")]
        public int? GroupId { get; set; }

        [JsonPropertyName("groupName")]
        public string? GroupName { get; set; }
    }
}
