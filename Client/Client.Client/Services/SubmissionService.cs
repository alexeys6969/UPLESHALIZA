using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.JSInterop;
using WebClient.DTO.Submissions;
using Microsoft.AspNetCore.Components.Forms;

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

        public async Task<SubmissionDto?> CreateWithFileAsync(int assignmentId, int studentId, IBrowserFile file)
        {
            var token = await _js.InvokeAsync<string?>("sessionStorage.getItem", "authToken");

            // Собираем форму, как если бы мы отправляли её через HTML <form enctype="multipart/form-data">
            using var content = new MultipartFormDataContent();

            // Добавляем числовые поля как строки (бэкенд сам сконвертирует их в int)
            content.Add(new StringContent(assignmentId.ToString()), "AssignmentId");
            content.Add(new StringContent(studentId.ToString()), "StudentId");

            // Добавляем сам файл
            // maxAllowedSize ограничивает размер буфера при чтении (20 МБ)
            var fileContent = new StreamContent(file.OpenReadStream(maxAllowedSize: 20 * 1024 * 1024));
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
            content.Add(fileContent, "File", file.Name); // Имя "File" должно точно совпадать с полем IFormFile File на бэкенде!

            var request = new HttpRequestMessage(HttpMethod.Post, "api/coursework-submissions")
            {
                Content = content
            };

            if (!string.IsNullOrWhiteSpace(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await _http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                // Можно прочитать текст ошибки с бэкенда для отладки
                var errorText = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"Ошибка загрузки: {errorText}");
                return null;
            }

            return await response.Content.ReadFromJsonAsync<SubmissionDto>();
        }
    }
}