using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.JSInterop;
using WebClient.DTO.AIReviews;
using WebClient.DTO.Submissions;

namespace WebClient.Services
{
    public class AIReviewService
    {
        private readonly HttpClient _http;
        private readonly IJSRuntime _js;

        public AIReviewService(HttpClient http, IJSRuntime js)
        {
            _http = http;
            _js = js;
        }

        public async Task<List<AIReviewDto>> GetBySubmissionAsync(int submissionId)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"api/ai-reviews/submission/{submissionId}");
            await AttachTokenAsync(request);
            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return new();
            return await response.Content.ReadFromJsonAsync<List<AIReviewDto>>() ?? new();
        }

        public async Task<AIReviewDto?> CreateAsync(CreateAIReviewDto dto)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/ai-reviews")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<AIReviewDto>();
        }

        private async Task AttachTokenAsync(HttpRequestMessage request)
        {
            var token = await _js.InvokeAsync<string?>("sessionStorage.getItem", "authToken");
            if (!string.IsNullOrWhiteSpace(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }
}