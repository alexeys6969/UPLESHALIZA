
using Microsoft.JSInterop;
using System.Text.Json;
using WebClient.DTO.Auth;

namespace WebClient.Services
{
    public class CurrentUser
    {
        private readonly IJSRuntime _js;
        private AuthUserDto? _cachedUser;

        public CurrentUser(IJSRuntime js)
        {
            _js = js;
        }

        public async Task<AuthUserDto?> GetUserAsync()
        {
            if (_cachedUser != null)
                return _cachedUser;

            var json = await _js.InvokeAsync<string?>(
                "sessionStorage.getItem",
                "authUser"
            );

            if (string.IsNullOrWhiteSpace(json))
                return null;

            _cachedUser = JsonSerializer.Deserialize<AuthUserDto>(json);

            return _cachedUser;
        }

        public async Task<string?> GetTokenAsync()
        {
            return await _js.InvokeAsync<string?>(
                "sessionStorage.getItem",
                "authToken"
            );
        }

        public async Task<bool> IsAuthenticatedAsync()
        {
            var token = await GetTokenAsync();
            return !string.IsNullOrWhiteSpace(token);
        }

        public async Task<bool> IsStudentAsync()
        {
            var user = await GetUserAsync();
            return user?.IsStudent == true;
        }

        public async Task<bool> IsTeacherAsync()
        {
            var user = await GetUserAsync();
            return user?.Role == "Teacher";
        }

        public void ClearCache()
        {
            _cachedUser = null;
        }
    }
}
