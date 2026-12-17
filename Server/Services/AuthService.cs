
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Server.DTO.Auth;

namespace Server.Services
{
    public class AuthService : IAuthService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public AuthService(
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
        {
            // Отправляем логин и пароль коллегам.
            var response = await _httpClient.PostAsJsonAsync(
                "Auth/token",
                dto
            );

            // Неверный логин или пароль.
            if (response.StatusCode == HttpStatusCode.Unauthorized ||
                response.StatusCode == HttpStatusCode.BadRequest)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            // Получаем ответ внешнего API.
            var remoteResponse =
                await response.Content.ReadFromJsonAsync<RemoteAuthResponseDto>();

            if (remoteResponse?.User == null ||
                string.IsNullOrWhiteSpace(remoteResponse.Token))
            {
                throw new InvalidOperationException(
                    "Удалённый API вернул некорректные данные."
                );
            }

            var user = remoteResponse.User;

            if (!user.IsActive)
                return null;

            // Генерируем собственный JWT.
            var token = GenerateJwtToken(user);

            return new AuthResponseDto
            {
                Token = token,
                ExpiresAt = DateTime.UtcNow.AddHours(2),

                User = new AuthUserDto
                {
                    Id = user.Id,
                    Email = user.Email,
                    Role = user.Role,
                    FullName = user.FullName ?? user.DisplayName ?? "",
                    ApplicantId = user.ApplicantId,
                    EmployeeId = user.EmployeeId,
                    IsStudent = user.IsStudent
                }
            };
        }

        private string GenerateJwtToken(RemoteUserDto user)
        {
            var jwtSettings = _configuration.GetSection("Jwt");

            var secretKey = jwtSettings["SecretKey"]
                ?? throw new InvalidOperationException(
                    "Не задан Jwt:SecretKey."
                );

            var issuer = jwtSettings["Issuer"];
            var audience = jwtSettings["Audience"];

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(secretKey)
            );

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256
            );

            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.Id.ToString()
                ),
                new Claim(
                    ClaimTypes.Email,
                    user.Email
                ),
                new Claim(
                    ClaimTypes.Role,
                    user.Role
                ),
                new Claim(
                    ClaimTypes.Name,
                    user.FullName ?? user.DisplayName ?? ""
                )
            };

            if (user.ApplicantId.HasValue)
            {
                claims.Add(new Claim(
                    "applicantId",
                    user.ApplicantId.Value.ToString()
                ));
            }

            if (user.EmployeeId.HasValue)
            {
                claims.Add(new Claim(
                    "employeeId",
                    user.EmployeeId.Value.ToString()
                ));
            }

            var expiresAt = DateTime.UtcNow.AddHours(2);

            var jwt = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expiresAt,
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(jwt);
        }
    }
}