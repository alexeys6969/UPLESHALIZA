using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.JSInterop;
using WebClient.DTO.Submissions;

namespace WebClient.Services
{
    public class SubmissionService
    {
        private readonly HttpClient _http;
        private readonly IJSRuntime _js;

        public SubmissionService(HttpClient http, IJSRuntime js)
        {
            _http = http;
            _js = js;
        }

        public async Task<SubmissionDto?> GetByIdAsync(int id)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/coursework-submissions/{id}");
            await AttachTokenAsync(request);
            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<SubmissionDto>();
        }

        public async Task<List<SubmissionDto>> GetByAssignmentAsync(int assignmentId)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/coursework-submissions/assignment/{assignmentId}");
            await AttachTokenAsync(request);
            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return new();
            return await response.Content.ReadFromJsonAsync<List<SubmissionDto>>() ?? new();
        }

        public async Task<SubmissionDto?> CreateAsync(CreateSubmissionDto dto)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/coursework-submissions")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<SubmissionDto>();
        }

        public async Task<bool> UpdateStatusAsync(int id, string status)
        {
            var request = new HttpRequestMessage(HttpMethod.Patch, $"api/coursework-submissions/{id}/status")
            {
                Content = JsonContent.Create(status)
            };
            await AttachTokenAsync(request);
            var response = await _http.SendAsync(request);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateGradeAsync(int id, decimal grade)
        {
            var dto = new UpdateGradeDto { Grade = grade };
            var request = new HttpRequestMessage(HttpMethod.Patch, $"api/coursework-submissions/{id}/grade")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            var response = await _http.SendAsync(request);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateAsync(int id, UpdateSubmissionDto dto)
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"api/coursework-submissions/{id}")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            var response = await _http.SendAsync(request);
            return response.IsSuccessStatusCode;
        }

        private async Task AttachTokenAsync(HttpRequestMessage request)
        {
            var token = await _js.InvokeAsync<string?>("sessionStorage.getItem", "authToken");
            if (!string.IsNullOrWhiteSpace(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }
}