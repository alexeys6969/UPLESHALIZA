using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Server.Services
{
    public class AIAnalysisService //Сервис для работы с GigaChat
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;
        private string? _accessToken;
        private DateTime _tokenExpiresAtUtc;

        public AIAnalysisService(HttpClient http, IConfiguration config)
        {
            _http = http;
            _config = config;
        }

        // Получение токена доступа
        private async Task<string> GetAccessTokenAsync()
        {
            if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _tokenExpiresAtUtc)
                return _accessToken;

            var authKey = _config["GigaChat:AuthKey"];
            var scope = _config["GigaChat:Scope"] ?? "GIGACHAT_API_PERS";

            if (string.IsNullOrWhiteSpace(authKey))
                throw new InvalidOperationException("GigaChat:AuthKey не задан в конфигурации.");

            var request = new HttpRequestMessage(HttpMethod.Post,
                "https://ngw.devices.sberbank.ru:9443/api/v2/oauth");
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", authKey);
            request.Headers.Add("RqUID", Guid.NewGuid().ToString());
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["scope"] = scope
            });

            var response = await _http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Не удалось получить токен GigaChat: {response.StatusCode} {json}");

            using var doc = JsonDocument.Parse(json);
            _accessToken = doc.RootElement.GetProperty("access_token").GetString();
            var expiresAtMs = doc.RootElement.GetProperty("expires_at").GetInt64();
            _tokenExpiresAtUtc = DateTimeOffset.FromUnixTimeMilliseconds(expiresAtMs).UtcDateTime.AddMinutes(-2);

            return _accessToken!;
        }

        // Анализ текста курсовой работы
        public async Task<(decimal Score, string Feedback, string Model)> AnalyzeAsync(string workText)
        {
            var token = await GetAccessTokenAsync();
            var model = _config["GigaChat:Model"] ?? "GigaChat:latest";

            const int maxChars = 12000;
            if (workText.Length > maxChars)
                workText = workText.Substring(0, maxChars) + "\n\n[текст обрезан из-за длины]";

            var prompt = BuildPrompt(workText);

            var body = new
            {
                model = model,
                messages = new[]
                {
                    new { role = "system", content = "Ты — строгий преподаватель, проверяющий курсовые работы. Отвечай ТОЛЬКО валидным JSON без markdown-разметки." },
                    new { role = "user", content = prompt }
                },
                temperature = 0.2,
                max_tokens = 1500
            };

            var request = new HttpRequestMessage(HttpMethod.Post,
                "https://gigachat.devices.sberbank.ru/api/v1/chat/completions");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            var response = await _http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Ошибка GigaChat: {response.StatusCode} {json}");

            using var doc = JsonDocument.Parse(json);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? "";

            return ParseResult(content, model);
        }

        private static string BuildPrompt(string text)
        {
            return "Оцени курсовую работу студента по 100-балльной шкале.\n\n" +
                   "Критерии:\n" +
                   "- Структура и логика изложения (20)\n" +
                   "- Глубина раскрытия темы (30)\n" +
                   "- Работа с источниками (20)\n" +
                   "- Оформление (15)\n" +
                   "- Выводы (15)\n\n" +
                   "Верни ТОЛЬКО JSON вида:\n" +
                   "{\"score\": 85, \"feedback\": \"развёрнутый отзыв на русском языке\"}\n\n" +
                   "Текст работы:\n" +
                   text;
        }
        // Парсинг ответа
        private static (decimal, string, string) ParseResult(string content, string model)
        {
            var jsonMatch = Regex.Match(content, @"\{[\s\S]*?\}");
            if (!jsonMatch.Success)
                return (0m, "Не удалось получить валидный ответ от ИИ.", model);

            try
            {
                using var doc = JsonDocument.Parse(jsonMatch.Value);
                var score = doc.RootElement.GetProperty("score").GetDecimal();
                var feedback = doc.RootElement.GetProperty("feedback").GetString() ?? content;

                // Ограничиваем оценку диапазоном 0-100
                score = score < 0 ? 0 : (score > 100 ? 100 : score);

                return (score, feedback.Trim(), model);
            }
            catch
            {
                return (0m, content.Trim(), model);
            }
        }
    }
}