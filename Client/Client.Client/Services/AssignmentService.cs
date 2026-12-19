using System.Net.Http.Headers;
using System.Net.Http.Json;
using WebClient.DTO.Assignments;

namespace WebClient.Services
{
    public class AssignmentService
    {
        private readonly HttpClient _httpClient;
        private readonly CurrentUser _currentUser;

        public AssignmentService(
            HttpClient httpClient,
            CurrentUser currentUser)
        {
            _httpClient = httpClient;
            _currentUser = currentUser;
        }
        public async Task<bool> UpdateAsync(int id, UpdateAssignmentDto dto)
        {
            var token = await _currentUser.GetTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
                throw new UnauthorizedAccessException("Необходимо авторизоваться.");

            using var request = new HttpRequestMessage(HttpMethod.Put, $"api/coursework-assignments/{id}")
            {
                Content = JsonContent.Create(dto)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }

        public async Task<List<AssignmentDto>> GetMyAssignmentsAsync()
        {
            var token = await _currentUser.GetTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
                throw new UnauthorizedAccessException("Необходимо авторизоваться.");

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                "api/coursework-assignments/my"
            );
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request);

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                throw new UnauthorizedAccessException("Сессия истекла или нет доступа.");

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<AssignmentDto>>()
                ?? new List<AssignmentDto>();
        }

        public async Task<List<AssignmentDto>> GetAllAsync()
        {
            var token = await _currentUser.GetTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
                throw new UnauthorizedAccessException("Необходимо авторизоваться.");

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                "api/coursework-assignments"
            );
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<AssignmentDto>>()
                ?? new List<AssignmentDto>();
        }

        public async Task<AssignmentDto?> GetByIdAsync(int id)
        {
            var token = await _currentUser.GetTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
                throw new UnauthorizedAccessException("Необходимо авторизоваться.");

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"api/coursework-assignments/{id}"
            );
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<AssignmentDto>();
        }
    }
}