using Microsoft.JSInterop;
using System.Net.Http.Json;
using WebClient.DTO.Auth;

namespace WebClient.Services
{
    public class AuthService
    {
        private readonly HttpClient _httpClient;
        private readonly IJSRuntime _js;

        public AuthService(HttpClient httpClient, IJSRuntime js)
        {
            _httpClient = httpClient;
            _js = js;
        }

        public async Task<(AuthResponseDto? Data, string? Error)>
            LoginAsync(LoginDto dto)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                    "api/auth/login",
                    dto
                );

                if (!response.IsSuccessStatusCode)
                {
                    if ((int)response.StatusCode == 401)
                    {
                        return (null, "Неверный email или пароль.");
                    }

                    return (null, $"Ошибка сервера: {(int)response.StatusCode}.");
                }

                var result = await response.Content
                    .ReadFromJsonAsync<AuthResponseDto>();

                if (result == null || string.IsNullOrWhiteSpace(result.Token))
                {
                    return (null, "Сервер вернул некорректный ответ.");
                }

                // Сохраняем JWT до закрытия вкладки браузера.
                await _js.InvokeVoidAsync(
                    "sessionStorage.setItem",
                    "authToken",
                    result.Token
                );

                // Сохраняем информацию о пользователе.
                await _js.InvokeVoidAsync(
                    "sessionStorage.setItem",
                    "authUser",
                    System.Text.Json.JsonSerializer.Serialize(result.User)
                );

                await _js.InvokeVoidAsync(
                    "sessionStorage.setItem",
                    "studentProfile",
                    System.Text.Json.JsonSerializer.Serialize(result.Student)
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
            catch (Exception)
            {
                return (null, "Произошла ошибка при авторизации.");
            }
        }

        public async Task<string?> GetTokenAsync()
        {
            return await _js.InvokeAsync<string?>(
                "sessionStorage.getItem",
                "authToken"
            );
        }

        public async Task LogoutAsync()
        {
            await _js.InvokeVoidAsync(
                "sessionStorage.removeItem",
                "authToken"
            );

            await _js.InvokeVoidAsync(
                "sessionStorage.removeItem",
                "authUser"
            );
        }
    }
}
