using Microsoft.AspNetCore.Mvc;
using Server.DTO.Auth;
using Server.Services;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Server.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>
        /// Авторизует пользователя через удалённую информационную систему.
        /// </summary>
        /// <param name="dto">Email и пароль пользователя.</param>
        /// <returns>JWT-токен и информация о пользователе.</returns>
        /// <response code="200">Авторизация успешна.</response>
        /// <response code="400">Некорректные данные.</response>
        /// <response code="401">Неверный логин или пароль либо аккаунт неактивен.</response>
        /// <response code="502">Удалённая система недоступна или вернула ошибку.</response>
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            try
            {
                var result = await _authService.LoginAsync(dto);

                if (result == null)
                {
                    return Unauthorized(new
                    {
                        message = "Неверный email или пароль, либо аккаунт неактивен."
                    });
                }

                return Ok(result);
            }
            catch (HttpRequestException)
            {
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { message = "Удалённая система авторизации недоступна." }
                );
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { message = "Истекло время ожидания ответа удалённой системы." }
                );
            }
            catch (InvalidOperationException)
            {
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { message = "Удалённая система вернула некорректный ответ." }
                );
            }
        }

        /// <summary>
        /// Получает информацию о текущем авторизованном пользователе.
        /// </summary>
        [Authorize]
        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            return Ok(new
            {
                Id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                Email = User.FindFirst(ClaimTypes.Email)?.Value,
                FullName = User.FindFirst(ClaimTypes.Name)?.Value,
                Role = User.FindFirst(ClaimTypes.Role)?.Value,
                ApplicantId = User.FindFirst("applicantId")?.Value,
                EmployeeId = User.FindFirst("employeeId")?.Value
            });
        }
    }
}
