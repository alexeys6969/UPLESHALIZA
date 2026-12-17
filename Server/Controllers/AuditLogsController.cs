using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Context;
using Server.DTO.Audit;

namespace Server.Controllers
{
    [ApiController]
    [Route("api/audit-logs")]
    public class AuditLogsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AuditLogsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [ProducesResponseType(typeof(AuditLogListResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50,
            [FromQuery] string? action = null,
            [FromQuery] int? userId = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 200) pageSize = 50;

            var query = _context.AuditLogs.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(action))
                query = query.Where(x => x.Action == action);

            if (userId.HasValue)
                query = query.Where(x => x.UserId == userId.Value);

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new AuditLogDto
                {
                    Id = x.Id,
                    UserId = x.UserId,
                    UserName = x.UserName,
                    UserRole = x.UserRole,
                    Action = x.Action,
                    HttpMethod = x.HttpMethod,
                    RequestPath = x.RequestPath,
                    RequestBody = x.RequestBody,
                    StatusCode = x.StatusCode,
                    IpAddress = x.IpAddress,
                    CreatedAt = x.CreatedAt
                })
                .ToListAsync();

            return Ok(new AuditLogListResponse
            {
                Total = total,
                Page = page,
                PageSize = pageSize,
                Items = items
            });
        }

        [HttpGet("stats")]
        [ProducesResponseType(typeof(IEnumerable<AuditStatDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStats()
        {
            var since = DateTime.UtcNow.AddDays(-7);

            var stats = await _context.AuditLogs
                .AsNoTracking()
                .Where(x => x.CreatedAt >= since)
                .GroupBy(x => x.Action)
                .Select(g => new AuditStatDto { Action = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToListAsync();

            return Ok(stats);
        }
    }
}