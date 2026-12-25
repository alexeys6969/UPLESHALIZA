
using System.Net;
using System.Net.Http.Json;
using Microsoft.JSInterop;
using WebClient.DTO.Auth;
using System.Text.Json;


namespace WebClient.Services
{
    public class AuthService
    {
        private readonly HttpClient _httpClient;
        private readonly IJSRuntime _jsRuntime;

        public AuthService(
            HttpClient httpClient,
            IJSRuntime jsRuntime)
        {
            _httpClient = httpClient;
            _jsRuntime = jsRuntime;
        }

        /// <summary>
        /// Выполняет авторизацию пользователя и сохраняет токен в sessionStorage.
        /// </summary>
        /// <param name="dto">Данные для входа (логин и пароль).</param>
        /// <returns>Кортеж с данными ответа и ошибкой (если есть).</returns>
        public async Task<(AuthResponseDto? Data, string? Error)> LoginAsync(
            LoginDto dto)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                    "api/auth/login",
                    dto
                );

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return (null, "Неверный логин или пароль.");
                }

                if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    return (null, "Проверьте правильность введённых данных.");
                }

                if (!response.IsSuccessStatusCode)
                {
                    return (null, "Ошибка сервера. Попробуйте позже.");
                }

                var result = await response.Content
                    .ReadFromJsonAsync<AuthResponseDto>();

                if (result == null || string.IsNullOrWhiteSpace(result.Token))
                {
                    return (null, "Сервер вернул некорректный ответ.");
                }

                await _jsRuntime.InvokeVoidAsync(
                    "sessionStorage.setItem",
                    "authToken",
                    result.Token
                );

                await _jsRuntime.InvokeVoidAsync(
                    "sessionStorage.setItem",
                    "authUser",
                    JsonSerializer.Serialize(result.User)
                );

                return (result, null);
            }
            catch (HttpRequestException)
            {
                return (null, "Не удалось подключиться к серверу.");
            }
            catch (TaskCanceledException)
            {
                return (null, "Время ожидания ответа сервера истекло.");
            }
        }

        public async Task LogoutAsync()
        {
            await _jsRuntime.InvokeVoidAsync(
                "sessionStorage.removeItem",
                "authToken"
            );

            await _jsRuntime.InvokeVoidAsync(
                "sessionStorage.removeItem",
                "authUser"
            );
        }
    }
}
