using CariTakip.Domain.Entities;
using CariTakip.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
namespace CariTakip.WebApi.Services;

public class AuditService : IAuditService
{
    private readonly AppDbContext _context;
    private readonly ILogger<AuditService> _logger;

    public AuditService(AppDbContext context, ILogger<AuditService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task LogAsync(AuditLog auditLog)
    {
        try
        {
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Audit log kaydedilemedi: {@AuditLog}", auditLog);
        }
    }

    public async Task<List<AuditLog>> GetUserActionsAsync(string userId, int days = 30)
    {
        var fromDate = DateTime.UtcNow.AddDays(-days);

        return await _context.AuditLogs
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.Timestamp >= fromDate)
            .OrderByDescending(x => x.Timestamp)
            .Take(1000) // Limit için
            .ToListAsync();
    }

    public async Task<List<AuditLog>> GetSystemLogsAsync(DateTime from, DateTime to)
    {
        return await _context.AuditLogs
            .AsNoTracking()
            .Where(x => x.Timestamp >= from && x.Timestamp <= to)
            .OrderByDescending(x => x.Timestamp)
            .Take(10000) // Limit için
            .ToListAsync();
    }

    public async Task CleanupOldLogsAsync(int daysToKeep = 90)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-daysToKeep);

        var oldLogs = _context.AuditLogs.Where(x => x.Timestamp < cutoffDate);
        _context.AuditLogs.RemoveRange(oldLogs);

        var deletedCount = await _context.SaveChangesAsync();
        _logger.LogInformation("{Count} adet eski audit log silindi", deletedCount);
    }
}