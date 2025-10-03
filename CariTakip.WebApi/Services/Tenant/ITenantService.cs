using CariTakip.Application.DTOs;
using CariTakip.Domain.Entities.Tenant;


namespace CariTakip.WebApi.Services;

    

    public interface ITenantService
    {
        Task<Tenant> CreateTenantAsync(CreateTenantDto dto, string userId);
        Task<Tenant> GetTenantAsync(Guid tenantId);
        Task<Tenant> GetTenantByCodeAsync(string tenantCode);
        Task<List<Tenant>> GetTenantsAsync(bool activeOnly = true);
        Task<Tenant> UpdateTenantAsync(Guid tenantId, UpdateTenantDto dto, string userId);
        Task DeactivateTenantAsync(Guid tenantId, string userId);
        Task<TenantUser> AddUserToTenantAsync(Guid tenantId, string userId, string role, string addedBy);
        Task RemoveUserFromTenantAsync(Guid tenantId, string userId, string removedBy);
        Task<List<TenantUser>> GetTenantUsersAsync(Guid tenantId);
        Task<TenantUsageDto> GetTenantUsageAsync(Guid tenantId);
    }


