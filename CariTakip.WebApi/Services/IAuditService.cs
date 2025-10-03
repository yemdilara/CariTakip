using CariTakip.Domain.Entities;

namespace CariTakip.WebApi.Services;
using CariTakip.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

public interface IAuditService
{
    Task LogAsync(AuditLog auditLog);
    Task<List<AuditLog>> GetUserActionsAsync(string userId, int days = 30);
    Task<List<AuditLog>> GetSystemLogsAsync(DateTime from, DateTime to);
    Task CleanupOldLogsAsync(int daysToKeep = 90);
}
