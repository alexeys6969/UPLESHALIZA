using System.Security.Claims;
using System.Text.Json;
using Server.Models;
using Server.Services;

namespace Server.Middleware
{
    public class AuditMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<AuditMiddleware> _logger;

        public AuditMiddleware(RequestDelegate next, ILogger<AuditMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, IAuditService auditService)
        {
            // Логируем только API-запросы
            if (!context.Request.Path.StartsWithSegments("/api"))
            {
                await _next(context);
                return;
            }

            var method = context.Request.Method;
            var path = context.Request.Path.Value ?? "";
            var isAuth = path.Contains("/api/auth/", StringComparison.OrdinalIgnoreCase);
            var isMutating = method is "POST" or "PUT" or "PATCH" or "DELETE";

            // Читаем тело запроса (только для нужных методов)
            string? requestBody = null;
            if (isAuth || isMutating)
            {
                requestBody = await ReadBodyAsync(context.Request);
            }

            // Передаём управление дальше
            await _next(context);

            // Логируем только авторизацию и изменяющие методы
            if (!isAuth && !isMutating) return;

            var log = new AuditLog
            {
                UserId = GetUserId(context),
                UserName = GetUserName(context),
                UserRole = GetUserRole(context),
                Action = ResolveAction(method, path),
                HttpMethod = method,
                RequestPath = path,
                RequestBody = Truncate(requestBody, 1500),
                StatusCode = context.Response.StatusCode,
                IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Truncate(context.Request.Headers.UserAgent.ToString(), 400),
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await auditService.LogAsync(log);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось записать audit-лог");
            }
        }

        private static int? GetUserId(HttpContext context)
        {
            // В твоём JWT: ClaimTypes.NameIdentifier = user.Id
            var claim = context.User.FindFirst(ClaimTypes.NameIdentifier);
            return claim != null && int.TryParse(claim.Value, out var id) ? id : null;
        }

        private static string? GetUserName(HttpContext context)
        {
            // В твоём JWT: ClaimTypes.Name = FullName ?? DisplayName
            return context.User.FindFirst(ClaimTypes.Name)?.Value
                ?? context.User.FindFirst(ClaimTypes.Email)?.Value;
        }

        private static string? GetUserRole(HttpContext context)
        {
            // В твоём JWT: ClaimTypes.Role = user.Role
            return context.User.FindFirst(ClaimTypes.Role)?.Value;
        }

        private static async Task<string?> ReadBodyAsync(HttpRequest request)
        {
            if (request.ContentLength is null or 0) return null;
            if (!request.Body.CanRead) return null;

            request.EnableBuffering();
            using var reader = new StreamReader(request.Body, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            request.Body.Position = 0;

            // Маскируем пароль в запросах авторизации
            if (body.Contains("password", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("email", out var email))
                        return JsonSerializer.Serialize(new { email = email.GetString() });
                }
                catch { }
                return "***masked***";
            }
            return body;
        }

        private static string ResolveAction(string method, string path)
        {
            if (path.Contains("/api/auth/login", StringComparison.OrdinalIgnoreCase)) return "Login";
            if (path.Contains("/api/auth/logout", StringComparison.OrdinalIgnoreCase)) return "Logout";

            var parts = path.Trim('/').Split('/');
            // parts: ["api", "coursework-submissions", "5", "grade"]
            var resource = parts.Length >= 2 ? parts[1] : "unknown";
            return $"{method}_{resource}";
        }

        private static string? Truncate(string? value, int max)
        {
            if (value == null) return null;
            return value.Length > max ? value[..max] : value;
        }
    }
}