using CariTakip.WebApi.Services;

public class TenantMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TenantMiddleware> _logger;

    public TenantMiddleware(RequestDelegate next, IServiceProvider serviceProvider, ILogger<TenantMiddleware> logger)
    {
        _next = next;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Tenant'ı belirle (subdomain, header, query parameter)
        var tenantCode = GetTenantCode(context);

        if (!string.IsNullOrEmpty(tenantCode))
        {
            using var scope = _serviceProvider.CreateScope();
            var tenantService = scope.ServiceProvider.GetRequiredService<ITenantService>();

            try
            {
                var tenant = await tenantService.GetTenantByCodeAsync(tenantCode);

                if (tenant != null && tenant.IsActive)
                {
                    // Tenant bilgilerini context'e ekle
                    context.Items["TenantId"] = tenant.Id;
                    context.Items["TenantCode"] = tenant.Code;
                    context.Items["TenantName"] = tenant.Name;
                    context.Items["ConnectionString"] = tenant.ConnectionString;

                    _logger.LogDebug("Tenant belirlendi: {TenantCode}", tenant.Code);
                }
                else
                {
                    context.Response.StatusCode = 404;
                    await context.Response.WriteAsync("Tenant bulunamadı veya aktif değil.");
                    return;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tenant bilgisi alınamadı: {TenantCode}", tenantCode);
                context.Response.StatusCode = 500;
                await context.Response.WriteAsync("Tenant bilgisi alınamadı.");
                return;
            }
        }

        await _next(context);
    }

    private string? GetTenantCode(HttpContext context)
    {
        // 1. Subdomain'den al (tenant.domain.com)
        var host = context.Request.Host.Host;
        var hostParts = host.Split('.');
        if (hostParts.Length > 2)
        {
            return hostParts[0];
        }

        // 2. Header'dan al
        if (context.Request.Headers.TryGetValue("X-Tenant-Code", out var tenantHeader))
        {
            return tenantHeader.FirstOrDefault();
        }

        // 3. Query parameter'dan al
        if (context.Request.Query.TryGetValue("tenant", out var tenantQuery))
        {
            return tenantQuery.FirstOrDefault();
        }

        return null;
    }
}
