using Server.Models;

namespace Server.Services
{
    public interface IAuditService
    {
        Task LogAsync(AuditLog log);
    }
}