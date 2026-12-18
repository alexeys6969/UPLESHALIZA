using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Server.DTO.Auth;

namespace Server.Services
{
    public class AuthService : IAuthService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public AuthService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Password) || string.IsNullOrWhiteSpace(dto.Login))
                return null;

            // Если передан Login — авторизуем преподавателя.
            if (dto.Login.Contains('@'))
            {
                return await LoginStudentAsync(dto);
            }
            return await LoginTeacherAsync(dto);
        }

        // -------------------------------------------------
        // АВТОРИЗАЦИЯ СТУДЕНТА
        // -------------------------------------------------

        private async Task<AuthResponseDto?> LoginStudentAsync(LoginDto dto)
        {
            var client = _httpClientFactory.CreateClient("RemoteApi");

            var response = await client.PostAsJsonAsync(
                "Auth/token",
                new
                {
                    email = dto.Login,
                    password = dto.Password
                }
            );

            if (response.StatusCode == HttpStatusCode.Unauthorized ||
                response.StatusCode == HttpStatusCode.BadRequest)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"API студентов вернул HTTP {(int)response.StatusCode}. " +
                    $"Ответ: {responseBody}"
                );
            }

            if (string.IsNullOrWhiteSpace(responseBody) ||
                !responseBody.TrimStart().StartsWith("{"))
            {
                throw new InvalidOperationException(
                    $"API студентов вернул не JSON. Ответ: {responseBody}"
                );
            }

            var remoteResponse =
                System.Text.Json.JsonSerializer.Deserialize<RemoteAuthResponseDto>(
                    responseBody,
                    new System.Text.Json.JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }
                );

            if (remoteResponse?.User == null ||
                string.IsNullOrWhiteSpace(remoteResponse.Token))
            {
                throw new InvalidOperationException(
                    "Удалённый API авторизации студентов вернул некорректные данные."
                );
            }

            var user = remoteResponse.User;

            if (!user.IsActive)
                return null;

            var fullName = user.FullName ?? user.DisplayName ?? "";

            var localToken = GenerateJwtToken(
                user.Id,
                user.Email,
                user.Role,
                fullName,
                user.ApplicantId,
                user.EmployeeId,
                null
            );

            return new AuthResponseDto
            {
                Token = localToken,
                ExpiresAt = DateTime.UtcNow.AddHours(2),

                User = new AuthUserDto
                {
                    Id = user.Id,
                    Email = user.Email,
                    Role = user.Role,
                    FullName = fullName,
                    ApplicantId = user.ApplicantId,
                    EmployeeId = user.EmployeeId,
                    IsStudent = user.IsStudent
                }
            };
        }

        // -------------------------------------------------
        // АВТОРИЗАЦИЯ ПРЕПОДАВАТЕЛЯ
        // -------------------------------------------------

        private async Task<AuthResponseDto?> LoginTeacherAsync(LoginDto dto)
        {
            var teacherHiringClient =
                _httpClientFactory.CreateClient("TeacherHiringApi");

            // 1. Проверяем логин и пароль в TeacherHiring.
            var loginResponse = await teacherHiringClient.PostAsJsonAsync(
                "api/auth/employee/login",
                new
                {
                    login = dto.Login,
                    password = dto.Password
                }
            );

            if (loginResponse.StatusCode == HttpStatusCode.Unauthorized ||
                loginResponse.StatusCode == HttpStatusCode.BadRequest)
            {
                return null;
            }

            loginResponse.EnsureSuccessStatusCode();

            var loginData =
                await loginResponse.Content.ReadFromJsonAsync<TeacherLoginResponseDto>();

            if (loginData == null ||
                string.IsNullOrWhiteSpace(loginData.Token))
            {
                throw new InvalidOperationException(
                    "TeacherHiring вернул некорректный ответ авторизации."
                );
            }

            // 2. Получаем список сотрудников.
            // Передаём внешний JWT на случай, если endpoint защищён.
            using var employeesRequest = new HttpRequestMessage(
                HttpMethod.Get,
                "api/Employees"
            );

            employeesRequest.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", loginData.Token);

            var employeesResponse =
                await teacherHiringClient.SendAsync(employeesRequest);

            employeesResponse.EnsureSuccessStatusCode();

            var employees =
                await employeesResponse.Content
                    .ReadFromJsonAsync<List<EmployeeDirectoryDto>>();

            if (employees == null || employees.Count == 0)
            {
                throw new InvalidOperationException(
                    "TeacherHiring не вернул список сотрудников."
                );
            }
            var employeesJson = System.Text.Json.JsonSerializer.Serialize(
            employees,
            new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true
            }
        );

            Console.WriteLine("=== TEACHER HIRING EMPLOYEES ===");
            Console.WriteLine(employeesJson);

            Console.WriteLine("=== LOGIN DATA ===");
            Console.WriteLine(
                System.Text.Json.JsonSerializer.Serialize(
                    loginData,
                    new System.Text.Json.JsonSerializerOptions
                    {
                        WriteIndented = true
                    }
                )
            );

            // 3. ВРЕМЕННО ищем сотрудника по ФИО.
            // Позже заменим на правильную связь userId -> employeeId.
            var matchingEmployees = employees
                .Where(e => NormalizeName(e.FullName) ==
                            NormalizeName(loginData.FullName))
                .ToList();

            if (matchingEmployees.Count != 1)
            {
                throw new InvalidOperationException(
                    "Не удалось однозначно определить employeeId преподавателя. " +
                    "Найдено совпадений: " + matchingEmployees.Count
                );
            }

            var employeeId = matchingEmployees[0].EmployeeId;

            // 4. Получаем преподавателей из StudyBD.
            var studyBdClient =
                _httpClientFactory.CreateClient("StudyBdApi");

            var teachers = await studyBdClient
                .GetFromJsonAsync<List<StudyBdTeacherDto>>("api/Teacher");

            if (teachers == null)
            {
                throw new InvalidOperationException(
                    "StudyBD не вернул список преподавателей."
                );
            }

            // 5. Находим преподавателя по employeeId.
            var teacherMatches = teachers
                .Where(t => t.ExternalId == employeeId)
                .ToList();

            if (teacherMatches.Count != 1)
            {
                throw new InvalidOperationException(
                    "Не удалось однозначно найти преподавателя в StudyBD. " +
                    "Найдено совпадений: " + teacherMatches.Count
                );
            }

            var teacher = teacherMatches[0];

            var fullName = string.Join(
                " ",
                new[]
                {
                    teacher.LastName,
                    teacher.FirstName,
                    teacher.MiddleName
                }.Where(x => !string.IsNullOrWhiteSpace(x))
            );

            // 6. Создаём собственный JWT.
            // Роль внутри нашего приложения — Teacher.
            var localToken = GenerateJwtToken(
                loginData.UserId,
                loginData.Login,
                "Teacher",
                fullName,
                null,
                employeeId,
                teacher.Id
            );

            return new AuthResponseDto
            {
                Token = localToken,
                ExpiresAt = DateTime.UtcNow.AddHours(2),

                User = new AuthUserDto
                {
                    Id = loginData.UserId,
                    Email = loginData.Login,
                    Role = "Teacher",
                    FullName = fullName,
                    EmployeeId = employeeId,
                    TeacherId = teacher.Id,
                    IsStudent = false
                }
            };
        }

        // -------------------------------------------------
        // ГЕНЕРАЦИЯ НАШЕГО JWT
        // -------------------------------------------------

        private string GenerateJwtToken(
            int userId,
            string email,
            string role,
            string fullName,
            int? applicantId,
            int? employeeId,
            int? teacherId)
        {
            var jwtSettings = _configuration.GetSection("Jwt");

            var secretKey = jwtSettings["SecretKey"]
                ?? throw new InvalidOperationException(
                    "Не задан Jwt:SecretKey."
                );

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
                    userId.ToString()
                ),
                new Claim(
                    ClaimTypes.Email,
                    email
                ),
                new Claim(
                    ClaimTypes.Role,
                    role
                ),
                new Claim(
                    ClaimTypes.Name,
                    fullName
                )
            };

            if (applicantId.HasValue)
            {
                claims.Add(new Claim(
                    "applicantId",
                    applicantId.Value.ToString()
                ));
            }

            if (employeeId.HasValue)
            {
                claims.Add(new Claim(
                    "employeeId",
                    employeeId.Value.ToString()
                ));
            }

            if (teacherId.HasValue)
            {
                claims.Add(new Claim(
                    "teacherId",
                    teacherId.Value.ToString()
                ));
            }

            var jwt = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(jwt);
        }

        private static string NormalizeName(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var parts = value
                .Trim()
                .ToLowerInvariant()
                .Replace('ё', 'е')
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            Array.Sort(parts, StringComparer.Ordinal);

            return string.Join(" ", parts);
        }

        // -------------------------------------------------
        // DTO ДЛЯ ОТВЕТОВ ВНЕШНИХ API
        // -------------------------------------------------

        private class RemoteAuthResponseDto
        {
            public string Token { get; set; } = "";
            public RemoteUserDto? User { get; set; }
        }

        private class RemoteUserDto
        {
            public int Id { get; set; }
            public string Email { get; set; } = "";
            public string Role { get; set; } = "";
            public bool IsActive { get; set; }
            public string? DisplayName { get; set; }
            public string? FullName { get; set; }
            public int? ApplicantId { get; set; }
            public int? EmployeeId { get; set; }
            public bool IsStudent { get; set; }
        }

        private class TeacherLoginResponseDto
        {
            public string Token { get; set; } = "";
            public DateTime ExpiresAt { get; set; }
            public int UserId { get; set; }
            public string Login { get; set; } = "";
            public string Role { get; set; } = "";
            public bool MustChangePassword { get; set; }
            public string FullName { get; set; } = "";
            public string? OrganizationName { get; set; }
        }

        private class EmployeeDirectoryDto
        {
            public int EmployeeId { get; set; }
            public string FullName { get; set; } = "";
            public string? Position { get; set; }
        }

        private class StudyBdTeacherDto
        {
            public int Id { get; set; }
            public int? ExternalId { get; set; }
            public string FirstName { get; set; } = "";
            public string MiddleName { get; set; } = "";
            public string LastName { get; set; } = "";
            public int RoleId { get; set; }
        }
    }
}