using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.JSInterop;
using WebClient.DTO.Audit;

namespace WebClient.Services
{
    public class AuditService
    {
        private readonly HttpClient _http;
        private readonly IJSRuntime _js;

        public AuditService(HttpClient http, IJSRuntime js)
        {
            _http = http;
            _js = js;
        }

        public async Task<AuditLogListResponse> GetLogsAsync(
            int page = 1, int pageSize = 50, string? action = null, int? userId = null)
        {
            var url = $"api/audit-logs?page={page}&pageSize={pageSize}";
            if (!string.IsNullOrWhiteSpace(action)) url += $"&action={Uri.EscapeDataString(action)}";
            if (userId.HasValue) url += $"&userId={userId.Value}";

            var request = new HttpRequestMessage(HttpMethod.Get, url);
            await AttachTokenAsync(request);

            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return new AuditLogListResponse();

            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<AuditLogListResponse>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new AuditLogListResponse();
        }

        public async Task<List<AuditStatDto>> GetStatsAsync()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "api/audit-logs/stats");
            await AttachTokenAsync(request);

            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return new List<AuditStatDto>();

            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<AuditStatDto>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new List<AuditStatDto>();
        }

        private async Task AttachTokenAsync(HttpRequestMessage request)
        {
            var token = await _js.InvokeAsync<string?>("sessionStorage.getItem", "authToken");
            if (!string.IsNullOrWhiteSpace(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }
}