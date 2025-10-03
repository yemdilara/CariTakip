using CariTakip.Application.DTOs;
using CariTakip.Application.DTOs.Tenant;
using CariTakip.Domain.Entities.Tenant;
using CariTakip.Infrastructure.Data;
using CariTakip.WebApi.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

public class TenantService : ITenantService
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TenantService> _logger;

    public TenantService(AppDbContext context, IConfiguration configuration, ILogger<TenantService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<Tenant> CreateTenantAsync(CreateTenantDto dto, string userId)
    {
        // Kod benzersizlik kontrolü
        var existingTenant = await _context.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Code.ToLower() == dto.Code.ToLower());

        if (existingTenant != null)
            throw new InvalidOperationException("Bu tenant kodu zaten kullanılıyor.");

        var tenant = new Tenant
        {
            Name = dto.Name,
            Code = dto.Code.ToUpper(),
            DatabaseName = $"CariTakip_{dto.Code}",
            IsActive = true,
            SubscriptionStartDate = DateTime.UtcNow,
            SubscriptionEndDate = DateTime.UtcNow.AddYears(1),
            SubscriptionPlan = dto.SubscriptionPlan,
            MaxUsers = GetMaxUsersByPlan(dto.SubscriptionPlan),
            MaxRecords = GetMaxRecordsByPlan(dto.SubscriptionPlan),
            ContactEmail = dto.ContactEmail,
            ContactPhone = dto.ContactPhone,
            Settings = dto.Settings != null ? JsonSerializer.Serialize(dto.Settings) : null
        };

        // Connection string oluştur
        var baseConnectionString = _configuration.GetConnectionString("Default")!;
        tenant.ConnectionString = baseConnectionString.Replace("CariTakipDb", tenant.DatabaseName);

        _context.Tenants.Add(tenant);

        // İlk kullanıcıyı admin olarak ekle
        var tenantUser = new TenantUser
        {
            TenantId = tenant.Id,
            UserId = userId,
            Role = "Admin",
            IsActive = true
        };

        _context.TenantUsers.Add(tenantUser);

        await _context.SaveChangesAsync();

        // Tenant veritabanını oluştur
        await CreateTenantDatabaseAsync(tenant);

        _logger.LogInformation("Yeni tenant oluşturuldu: {TenantCode}", tenant.Code);
        return tenant;
    }

    public async Task<Tenant> GetTenantAsync(Guid tenantId)
    {
        var tenant = await _context.Tenants.AsNoTracking()
            .Include(t => t.Users)
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        return tenant ?? throw new ArgumentException("Tenant bulunamadı.");
    }

    public async Task<Tenant> GetTenantByCodeAsync(string tenantCode)
    {
        var tenant = await _context.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Code.ToLower() == tenantCode.ToLower());

        return tenant ?? throw new ArgumentException("Tenant bulunamadı.");
    }

    public async Task<List<Tenant>> GetTenantsAsync(bool activeOnly = true)
    {
        var query = _context.Tenants.AsNoTracking()
            .Include(t => t.Users);

        if (activeOnly)
            query = query.Where(t => t.IsActive);

        return await query.OrderBy(t => t.Name).ToListAsync();
    }

    public async Task<Tenant> UpdateTenantAsync(Guid tenantId, UpdateTenantDto dto, string userId)
    {
        var tenant = await _context.Tenants.FindAsync(tenantId);
        if (tenant == null)
            throw new ArgumentException("Tenant bulunamadı.");

        tenant.Name = dto.Name;
        tenant.ContactEmail = dto.ContactEmail;
        tenant.ContactPhone = dto.ContactPhone;
        tenant.Settings = dto.Settings != null ? JsonSerializer.Serialize(dto.Settings) : tenant.Settings;

        if (dto.SubscriptionPlan != tenant.SubscriptionPlan)
        {
            tenant.SubscriptionPlan = dto.SubscriptionPlan;
            tenant.MaxUsers = GetMaxUsersByPlan(dto.SubscriptionPlan);
            tenant.MaxRecords = GetMaxRecordsByPlan(dto.SubscriptionPlan);
        }

        await _context.SaveChangesAsync();
        return tenant;
    }

    public async Task DeactivateTenantAsync(Guid tenantId, string userId)
    {
        var tenant = await _context.Tenants.FindAsync(tenantId);
        if (tenant == null)
            throw new ArgumentException("Tenant bulunamadı.");

        tenant.IsActive = false;
        await _context.SaveChangesAsync();

        _logger.LogWarning("Tenant deaktif edildi: {TenantCode} by {UserId}", tenant.Code, userId);
    }

    public async Task<TenantUser> AddUserToTenantAsync(Guid tenantId, string userId, string role, string addedBy)
    {
        var tenant = await _context.Tenants.FindAsync(tenantId);
        if (tenant == null)
            throw new ArgumentException("Tenant bulunamadı.");

        // Kullanıcı limitini kontrol et
        var currentUserCount = await _context.TenantUsers.CountAsync(tu => tu.TenantId == tenantId && tu.IsActive);
        if (currentUserCount >= tenant.MaxUsers)
            throw new InvalidOperationException("Tenant kullanıcı limitine ulaşılmış.");

        // Mevcut kullanıcı kontrolü
        var existingUser = await _context.TenantUsers
            .FirstOrDefaultAsync(tu => tu.TenantId == tenantId && tu.UserId == userId);

        if (existingUser != null)
        {
            if (existingUser.IsActive)
                throw new InvalidOperationException("Kullanıcı zaten bu tenant'a dahil.");

            existingUser.IsActive = true;
            existingUser.Role = role;
            await _context.SaveChangesAsync();
            return existingUser;
        }

        var tenantUser = new TenantUser
        {
            TenantId = tenantId,
            UserId = userId,
            Role = role,
            IsActive = true
        };

        _context.TenantUsers.Add(tenantUser);
        await _context.SaveChangesAsync();

        return tenantUser;
    }

    public async Task RemoveUserFromTenantAsync(Guid tenantId, string userId, string removedBy)
    {
        var tenantUser = await _context.TenantUsers
            .FirstOrDefaultAsync(tu => tu.TenantId == tenantId && tu.UserId == userId);

        if (tenantUser != null)
        {
            tenantUser.IsActive = false;
            await _context.SaveChangesAsync();
        }
    }

    public async Task<List<TenantUser>> GetTenantUsersAsync(Guid tenantId)
    {
        return await _context.TenantUsers.AsNoTracking()
            .Where(tu => tu.TenantId == tenantId && tu.IsActive)
            .Include(tu => tu.Tenant)
            .OrderBy(tu => tu.UserId)
            .ToListAsync();
    }

    public async Task<TenantUsageDto> GetTenantUsageAsync(Guid tenantId)
    {
        var tenant = await _context.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant == null)
            throw new ArgumentException("Tenant bulunamadı.");

        // Tenant specific veritabanına bağlan
        using var tenantContext = CreateTenantContext(tenant.ConnectionString!);

        var usage = new TenantUsageDto
        {
            TenantId = tenantId,
            TenantName = tenant.Name,
            SubscriptionPlan = tenant.SubscriptionPlan,
            CurrentUsers = await _context.TenantUsers.CountAsync(tu => tu.TenantId == tenantId && tu.IsActive),
            MaxUsers = tenant.MaxUsers,
            CurrentRecords = await GetTotalRecordCountAsync(tenantContext),
            MaxRecords = tenant.MaxRecords,
            SubscriptionStartDate = tenant.SubscriptionStartDate,
            SubscriptionEndDate = tenant.SubscriptionEndDate,
            IsActive = tenant.IsActive
        };

        return usage;
    }

    private async Task CreateTenantDatabaseAsync(Tenant tenant)
    {
        try
        {
            // Yeni veritabanı oluştur
            using var context = new AppDbContext(
                new DbContextOptionsBuilder<AppDbContext>()
                    .UseNpgsql(tenant.ConnectionString!)
                    .Options);

            await context.Database.EnsureCreatedAsync();

            _logger.LogInformation("Tenant veritabanı oluşturuldu: {DatabaseName}", tenant.DatabaseName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Tenant veritabanı oluşturulamadı: {DatabaseName}", tenant.DatabaseName);
            throw;
        }
    }

    private AppDbContext CreateTenantContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new AppDbContext(options);
    }

    private async Task<int> GetTotalRecordCountAsync(AppDbContext context)
    {
        var counts = await Task.WhenAll(
            context.Urunler.CountAsync(),
            context.Cariler.CountAsync(),
            context.Belgeler.CountAsync(),
            context.StokHareketler.CountAsync()
        );

        return counts.Sum();
    }

    private int GetMaxUsersByPlan(string plan)
    {
        return plan.ToLower() switch
        {
            "basic" => 5,
            "premium" => 25,
            "enterprise" => 100,
            _ => 5
        };
    }

    private int GetMaxRecordsByPlan(string plan)
    {
        return plan.ToLower() switch
        {
            "basic" => 10000,
            "premium" => 100000,
            "enterprise" => 1000000,
            _ => 10000
        };
    }
}
