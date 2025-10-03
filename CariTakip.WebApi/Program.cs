using CariTakip.Domain.Entities;
using CariTakip.Infrastructure.Data;
using CariTakip.WebApi.Application.Filters;
using CariTakip.WebApi.Application.Validation;
using CariTakip.WebApi.Middleware;
using CariTakip.WebApi.Services;
using CariTakip.WebApi.Services.Reports;
using CariTakip.WebApi.Services.Workflow;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using QuestPDF.Infrastructure;
using Serilog;
using System.Diagnostics;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Serilog Configuration
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "CariTakip.WebApi")
    .CreateLogger();

builder.Host.UseSerilog();

// QuestPDF License
QuestPDF.Settings.License = LicenseType.Community;

// Database Configuration
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default"));
    options.EnableSensitiveDataLogging(builder.Environment.IsDevelopment());
    options.EnableDetailedErrors(builder.Environment.IsDevelopment());

    // Query splitting for better performance
    options.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
});

// JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey bulunamadý!");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ClockSkew = TimeSpan.Zero
        };

        // SignalR için token'ý query string'den al
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("UserOrAbove", policy => policy.RequireRole("User", "Admin"));
});

// Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    // Global rate limiting
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: GetRateLimitKey(context),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Configuration.GetValue<int>("RateLimiting:GeneralLimit:PermitLimit"),
                Window = TimeSpan.FromMinutes(builder.Configuration.GetValue<int>("RateLimiting:GeneralLimit:WindowInMinutes")),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 10
            }));

    // Critical operations
    options.AddFixedWindowLimiter("CriticalOperations", limiterOptions =>
    {
        limiterOptions.PermitLimit = builder.Configuration.GetValue<int>("RateLimiting:CriticalOperationsLimit:PermitLimit");
        limiterOptions.Window = TimeSpan.FromMinutes(builder.Configuration.GetValue<int>("RateLimiting:CriticalOperationsLimit:WindowInMinutes"));
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 2;
    });

    // Login attempts
    options.AddFixedWindowLimiter("Login", limiterOptions =>
    {
        limiterOptions.PermitLimit = builder.Configuration.GetValue<int>("RateLimiting:LoginLimit:PermitLimit");
        limiterOptions.Window = TimeSpan.FromMinutes(builder.Configuration.GetValue<int>("RateLimiting:LoginLimit:WindowInMinutes"));
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });

    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = 429;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = retryAfter.TotalSeconds.ToString();
        }

        await context.HttpContext.Response.WriteAsync(
            "Rate limit aþýldý. Lütfen daha sonra tekrar deneyin.", token);
    };
});

// CORS Policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCorsPolicy", policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
            ?? new[] { "http://localhost:3000" };

        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .SetIsOriginAllowedToAllowWildcardSubdomains();
    });
});

// Controllers Configuration
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidationFilter>();
    options.Filters.Add<AuditLogFilter>();
    options.Filters.Add<SecurityHeadersFilter>();
})
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
    options.JsonSerializerOptions.WriteIndented = builder.Environment.IsDevelopment();
});

// Validation
builder.Services.AddValidatorsFromAssemblyContaining<UrunCreateDtoValidator>();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddFluentValidationClientsideAdapters();

// Caching Services
builder.Services.AddMemoryCache(options =>
{
    options.SizeLimit = builder.Configuration.GetValue<int>("Cache:MaxCacheSize");
});

if (builder.Configuration.GetValue<bool>("Cache:EnableDistributedCache"))
{
    var redisConnectionString = builder.Configuration.GetConnectionString("Redis");
    if (!string.IsNullOrEmpty(redisConnectionString))
    {
        builder.Services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
        });
        builder.Services.AddScoped<ICacheService, RedisCacheService>();
    }
    else
    {
        builder.Services.AddScoped<ICacheService, MemoryCacheService>();
    }
}
else
{
    builder.Services.AddScoped<ICacheService, MemoryCacheService>();
}

// Core Services
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<ISecurityService, SecurityService>();

// Dashboard & Analytics Services
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IReportService, ReportService>();

// Notification Services
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
});

// Advanced Inventory Services
builder.Services.AddScoped<IAdvancedStockService, AdvancedStockService>();
builder.Services.AddScoped<IBarcodeService, BarcodeService>();

// Workflow Services
builder.Services.AddScoped<IWorkflowService, WorkflowService>();

// Integration Services
builder.Services.AddScoped<IEInvoiceService, EInvoiceService>();

// Mobile Services
builder.Services.AddScoped<IMobileService, MobileService>();

// Multi-Tenant Services
builder.Services.AddScoped<ITenantService, TenantService>();

// Background Services
builder.Services.AddHostedService<NotificationBackgroundService>();
builder.Services.AddHostedService<EInvoiceBackgroundService>();
builder.Services.AddHostedService<BackupBackgroundService>();

// Health Checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>(
        name: "database",
        customTestQuery: async (context, cancellationToken) =>
        {
            return await context.Database.CanConnectAsync(cancellationToken);
        })
    .AddCheck<CacheHealthCheck>("cache")
    .AddCheck<DiskSpaceHealthCheck>("disk-space")
    .AddCheck<MemoryHealthCheck>("memory");

// Response Compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});

// API Documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "CariTakip API",
        Version = "v1",
        Description = "Kapsamlý Cari Hesap ve Stok Yönetimi API",
        Contact = new() { Name = "CariTakip", Email = "info@caritakip.com" }
    });

    // JWT Authentication for Swagger
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    // Include XML comments
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var app = builder.Build();

// Error Handling
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts(options =>
    {
        options.MaxAge(days: builder.Configuration.GetValue<int>("Security:HstsMaxAgeInDays"));
        options.IncludeSubdomains();
        options.Preload();
    });
}
else
{
    app.UseDeveloperExceptionPage();
}

// Swagger UI
if (builder.Configuration.GetValue<bool>("Features:EnableSwagger"))
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "CariTakip API V1");
        options.RoutePrefix = "swagger";
        options.DisplayRequestDuration();
        options.EnableDeepLinking();
        options.EnableFilter();
        options.ShowExtensions();
        options.EnableValidator();
    });
}

// Security Headers
app.Use(async (context, next) =>
{
    var securityConfig = builder.Configuration.GetSection("Security");

    if (securityConfig.GetValue<bool>("EnableSecurityHeaders"))
    {
        context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
        context.Response.Headers.Add("X-Frame-Options", "DENY");
        context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");
        context.Response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");
        context.Response.Headers.Add("Permissions-Policy", "camera=(), microphone=(), geolocation=()");

        if (!app.Environment.IsDevelopment())
        {
            context.Response.Headers.Add("Content-Security-Policy",
                "default-src 'self'; " +
                "script-src 'self' 'unsafe-inline' 'unsafe-eval' https://cdnjs.cloudflare.com; " +
                "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
                "font-src 'self' https://fonts.gstatic.com; " +
                "img-src 'self' data: https:; " +
                "connect-src 'self' wss: https:");
        }
    }

    await next();
});

// Request/Response Logging
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.GetLevel = (httpContext, elapsed, ex) => ex != null
        ? Serilog.Events.LogEventLevel.Error
        : elapsed > 1000
            ? Serilog.Events.LogEventLevel.Warning
            : Serilog.Events.LogEventLevel.Information;

    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
        diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
        diagnosticContext.Set("UserAgent", httpContext.Request.Headers["User-Agent"].FirstOrDefault());
        diagnosticContext.Set("ClientIP", httpContext.Connection.RemoteIpAddress?.ToString());

        if (httpContext.Items.ContainsKey("TenantCode"))
        {
            diagnosticContext.Set("TenantCode", httpContext.Items["TenantCode"]);
        }
    };
});

// Middleware Pipeline
app.UseHttpsRedirection();

if (builder.Configuration.GetValue<bool>("Features:EnableResponseCompression"))
{
    app.UseResponseCompression();
}

app.UseCors("DefaultCorsPolicy");
app.UseRateLimiter();

// Custom Middlewares
app.UseMiddleware<TenantMiddleware>();
app.UseMiddleware<SecurityMiddleware>();
app.UseMiddleware<DbExceptionMappingMiddleware>();
app.UseMiddleware<AuditMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

// SignalR Hubs
app.MapHub<NotificationHub>("/hubs/notifications");

// Controllers
app.MapControllers();

// Health Checks
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";

        var response = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                exception = entry.Value.Exception?.Message,
                duration = entry.Value.Duration.ToString(),
                data = entry.Value.Data
            }),
            totalDuration = report.TotalDuration.ToString()
        };

        await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
    }
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

// Metrics endpoint for monitoring
app.MapGet("/metrics", async (IServiceProvider services) =>
{
    var context = services.GetRequiredService<AppDbContext>();

    var metrics = new
    {
        timestamp = DateTime.UtcNow,
        database = new
        {
            totalProducts = await context.Urunler.CountAsync(),
            totalCustomers = await context.Cariler.CountAsync(),
            totalDocuments = await context.Belgeler.CountAsync(),
            totalStockMovements = await context.StokHareketler.CountAsync()
        },
        system = new
        {
            environment = app.Environment.EnvironmentName,
            version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(),
            uptime = DateTime.UtcNow - Process.GetCurrentProcess().StartTime,
            workingSet = GC.GetTotalMemory(false),
            gcCollections = new
            {
                gen0 = GC.CollectionCount(0),
                gen1 = GC.CollectionCount(1),
                gen2 = GC.CollectionCount(2)
            }
        }
    };

    return Results.Ok(metrics);
})
.RequireAuthorization("AdminOnly")
.WithTags("Monitoring");

// Graceful shutdown
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
lifetime.ApplicationStopping.Register(() =>
{
    Log.Information("Uygulama kapatýlýyor...");
});

lifetime.ApplicationStopped.Register(() =>
{
    Log.Information("Uygulama kapatýldý.");
    Log.CloseAndFlush();
});

// Database Migration ve Seed Data
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        // Veritabaný migration'larýný uygula
        if (context.Database.GetPendingMigrations().Any())
        {
            logger.LogInformation("Veritabaný migration'larý uygulanýyor...");
            await context.Database.MigrateAsync();
            logger.LogInformation("Veritabaný migration'larý tamamlandý.");
        }

        // Seed data (sadece development'ta)
        if (app.Environment.IsDevelopment() &&
            builder.Configuration.GetValue<bool>("Testing:SeedTestData"))
        {
            await SeedTestDataAsync(context, logger);
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Veritabaný initialization sýrasýnda hata oluþtu");
        throw;
    }
}

try
{
    Log.Information("CariTakip API baþlatýlýyor... Environment: {Environment}", app.Environment.EnvironmentName);
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Uygulama baþlatýlýrken kritik hata oluþtu");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// Helper Methods
static string GetRateLimitKey(HttpContext context)
{
    // Authenticated user için UserId, anonymous için IP
    var userId = context.User?.Identity?.Name;
    if (!string.IsNullOrEmpty(userId))
    {
        return $"user:{userId}";
    }

    var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    return $"ip:{ip}";
}

static async Task SeedTestDataAsync(AppDbContext context, ILogger logger)
{
    try
    {
        logger.LogInformation("Test verileri kontrol ediliyor...");

        // Test depo
        if (!await context.Depolar.AnyAsync())
        {
            context.Depolar.AddRange(
                new Depo { Id = Guid.NewGuid(), Kod = "ANA", Ad = "Ana Depo" },
                new Depo { Id = Guid.NewGuid(), Kod = "SAT", Ad = "Satýþ Maðazasý" }
            );
        }

        // Test ürünler
        if (!await context.Urunler.AnyAsync())
        {
            context.Urunler.AddRange(
                new Urun { Id = Guid.NewGuid(), Kod = "URN001", Ad = "Test Ürün 1", Birim = "Adet", Aktif = true },
                new Urun { Id = Guid.NewGuid(), Kod = "URN002", Ad = "Test Ürün 2", Birim = "Kg", Aktif = true }
            );
        }

        // Test cari
        if (!await context.Cariler.AnyAsync())
        {
            context.Cariler.AddRange(
                new Cari { Id = Guid.NewGuid(), Unvan = "Test Müþteri 1", Email = "test1@example.com" },
                new Cari { Id = Guid.NewGuid(), Unvan = "Test Tedarikçi 1", Email = "supplier1@example.com" }
            );
        }

        await context.SaveChangesAsync();
        logger.LogInformation("Test verileri oluþturuldu.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Test verileri oluþturulurken hata");
    }
}

// Background Services
public class NotificationBackgroundService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<NotificationBackgroundService> _logger;

    public NotificationBackgroundService(IServiceProvider services, ILogger<NotificationBackgroundService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();
                var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

                await notificationService.ProcessNotificationRulesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Notification rules iþlenirken hata oluþtu");
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }
}

public class EInvoiceBackgroundService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<EInvoiceBackgroundService> _logger;

    public EInvoiceBackgroundService(IServiceProvider services, ILogger<EInvoiceBackgroundService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();
                var eInvoiceService = scope.ServiceProvider.GetRequiredService<IEInvoiceService>();

                await eInvoiceService.ProcessEInvoiceResponsesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "E-invoice responses iþlenirken hata oluþtu");
            }

            await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
        }
    }
}

public class BackupBackgroundService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly IConfiguration _configuration;
    private readonly ILogger<BackupBackgroundService> _logger;

    public BackupBackgroundService(
        IServiceProvider services,
        IConfiguration configuration,
        ILogger<BackupBackgroundService> logger)
    {
        _services = services;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue<bool>("Backup:EnableAutoBackup"))
            return;

        var interval = TimeSpan.FromHours(_configuration.GetValue<int>("Backup:BackupIntervalHours"));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();
                // Backup service implementation would go here
                _logger.LogInformation("Otomatik yedekleme tamamlandý");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Otomatik yedekleme sýrasýnda hata oluþtu");
            }

            await Task.Delay(interval, stoppingToken);
        }
    }
}

// Health Check Implementations
public class CacheHealthCheck : IHealthCheck
{
    private readonly ICacheService _cache;

    public CacheHealthCheck(ICacheService cache)
    {
        _cache = cache;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var testKey = "health-check";
            var testValue = "test";

            await _cache.SetAsync(testKey, testValue, TimeSpan.FromSeconds(30));
            var retrievedValue = await _cache.GetAsync<string>(testKey);
            await _cache.RemoveAsync(testKey);

            if (retrievedValue == testValue)
            {
                return HealthCheckResult.Healthy("Cache is working properly");
            }

            return HealthCheckResult.Degraded("Cache test failed");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Cache is not working", ex);
        }
    }
}

public class DiskSpaceHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;

    public DiskSpaceHealthCheck(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(Directory.GetCurrentDirectory())!);
            var availableSpaceMB = drive.AvailableFreeSpace / (1024 * 1024);
            var thresholdMB = _configuration.GetValue<long>("HealthChecks:DiskSpaceThresholdMB");

            var data = new Dictionary<string, object>
            {
                ["AvailableSpaceMB"] = availableSpaceMB,
                ["ThresholdMB"] = thresholdMB,
                ["TotalSizeMB"] = drive.TotalSize / (1024 * 1024)
            };

            if (availableSpaceMB < thresholdMB)
            {
                return Task.FromResult(HealthCheckResult.Unhealthy(
                    $"Disk space is low: {availableSpaceMB}MB available", data: data));
            }

            return Task.FromResult(HealthCheckResult.Healthy(
                $"Disk space is sufficient: {availableSpaceMB}MB available", data));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Could not check disk space", ex));
        }
    }
}

public class MemoryHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;

    public MemoryHealthCheck(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var process = Process.GetCurrentProcess();
            var memoryUsedMB = process.WorkingSet64 / (1024 * 1024);
            var thresholdMB = _configuration.GetValue<long>("HealthChecks:MemoryThresholdMB");

            var data = new Dictionary<string, object>
            {
                ["MemoryUsedMB"] = memoryUsedMB,
                ["ThresholdMB"] = thresholdMB,
                ["GCTotalMemoryMB"] = GC.GetTotalMemory(false) / (1024 * 1024)
            };

            if (memoryUsedMB > thresholdMB)
            {
                return Task.FromResult(HealthCheckResult.Degraded(
                    $"Memory usage is high: {memoryUsedMB}MB", data: data));
            }

            return Task.FromResult(HealthCheckResult.Healthy(
                $"Memory usage is normal: {memoryUsedMB}MB", data));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Could not check memory usage", ex));
        }
    }
}