using CariTakip.Domain.Entities.Integration;
using CariTakip.Domain.Entities.Mobile;
using CariTakip.Domain.Entities.Workflow;
using CariTakip.Domain.Entities;
using CariTakip.Infrastructure.Data;
using CariTakip.WebApi.Services.Workflow;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;

namespace CariTakip.WebApi.Services.Workflow { 

public class WorkflowService : IWorkflowService
{
    private readonly AppDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly ILogger<WorkflowService> _logger;

    public WorkflowService(
        AppDbContext context,
        INotificationService notificationService,
        ILogger<WorkflowService> logger)
    {
        _context = context;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<WorkflowInstance> StartWorkflowAsync(string templateId, string entityType, string entityId, string userId)
    {
        var template = await _context.WorkflowTemplates
            .FirstOrDefaultAsync(t => t.Id == Guid.Parse(templateId) && t.IsActive);

        if (template == null)
            throw new ArgumentException("Workflow template bulunamadı veya aktif değil.");

        var instance = new WorkflowInstance
        {
            WorkflowTemplateId = template.Id,
            RelatedEntityType = entityType,
            RelatedEntityId = entityId,
            InitiatedBy = userId,
            Status = "Running",
            CurrentStep = GetFirstStep(template.Steps)
        };

        _context.WorkflowInstances.Add(instance);

        // İlk adımı oluştur
        var firstStepExecution = CreateStepExecution(instance, template.Steps);
        _context.WorkflowStepExecutions.Add(firstStepExecution);

        await _context.SaveChangesAsync();

        // Onaylayana bildirim gönder
        if (!string.IsNullOrEmpty(firstStepExecution.AssignedTo))
        {
            await _notificationService.SendNotificationAsync(
                firstStepExecution.AssignedTo,
                "Yeni Onay Talebi",
                $"{entityType} onayınızı bekliyor. Workflow: {template.Name}",
                "Info",
                "Workflow"
            );
        }

        _logger.LogInformation("Workflow başlatıldı: {InstanceId} - {Template}", instance.Id, template.Name);
        return instance;
    }

    public async Task<WorkflowInstance> ApproveStepAsync(Guid instanceId, string userId, string? comments = null)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var instance = await _context.WorkflowInstances
                .Include(i => i.WorkflowTemplate)
                .Include(i => i.StepExecutions)
                .FirstOrDefaultAsync(i => i.Id == instanceId);

            if (instance == null)
                throw new ArgumentException("Workflow instance bulunamadı.");

            if (instance.Status != "Running")
                throw new InvalidOperationException("Sadece çalışan workflow'lar onaylanabilir.");

            var currentStep = instance.StepExecutions
                .FirstOrDefault(s => s.StepName == instance.CurrentStep && s.Status == "Pending");

            if (currentStep == null)
                throw new InvalidOperationException("Onaylanacak adım bulunamadı.");

            if (currentStep.AssignedTo != userId)
                throw new UnauthorizedAccessException("Bu adımı onaylama yetkiniz yok.");

            // Adımı onayla
            currentStep.Status = "Approved";
            currentStep.ExecutedBy = userId;
            currentStep.ExecutedAt = DateTime.UtcNow;
            currentStep.Comments = comments;
            currentStep.Action = "Approve";

            // Sonraki adıma geç
            var workflowSteps = JsonSerializer.Deserialize<List<WorkflowStepDto>>(instance.WorkflowTemplate.Steps);
            var currentStepIndex = workflowSteps!.FindIndex(s => s.Name == instance.CurrentStep);

            if (currentStepIndex < workflowSteps.Count - 1)
            {
                // Sonraki adım var
                var nextStep = workflowSteps[currentStepIndex + 1];
                instance.CurrentStep = nextStep.Name;

                var nextStepExecution = new WorkflowStepExecution
                {
                    WorkflowInstanceId = instance.Id,
                    StepName = nextStep.Name,
                    StepOrder = nextStep.Order,
                    Status = "Pending",
                    AssignedTo = nextStep.AssignedTo,
                    AssignedAt = DateTime.UtcNow
                };

                _context.WorkflowStepExecutions.Add(nextStepExecution);

                // Sonraki onaylayana bildirim
                if (!string.IsNullOrEmpty(nextStep.AssignedTo))
                {
                    await _notificationService.SendNotificationAsync(
                        nextStep.AssignedTo,
                        "Onay Talebi",
                        $"{instance.RelatedEntityType} onayınızı bekliyor.",
                        "Info",
                        "Workflow"
                    );
                }
            }
            else
            {
                // Workflow tamamlandı
                instance.Status = "Completed";
                instance.CompletedAt = DateTime.UtcNow;
                instance.CompletedBy = userId;

                // Başlatana tamamlandı bildirimi
                await _notificationService.SendNotificationAsync(
                    instance.InitiatedBy,
                    "Workflow Tamamlandı",
                    $"{instance.RelatedEntityType} workflow'u tamamlandı.",
                    "Success",
                    "Workflow"
                );
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return instance;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Workflow adımı onaylanamadı: {InstanceId}", instanceId);
            throw;
        }
    }

    public async Task<WorkflowInstance> RejectStepAsync(Guid instanceId, string userId, string comments)
    {
        var instance = await _context.WorkflowInstances
            .Include(i => i.StepExecutions)
            .FirstOrDefaultAsync(i => i.Id == instanceId);

        if (instance == null)
            throw new ArgumentException("Workflow instance bulunamadı.");

        var currentStep = instance.StepExecutions
            .FirstOrDefault(s => s.StepName == instance.CurrentStep && s.Status == "Pending");

        if (currentStep == null || currentStep.AssignedTo != userId)
            throw new UnauthorizedAccessException("Bu adımı reddetme yetkiniz yok.");

        currentStep.Status = "Rejected";
        currentStep.ExecutedBy = userId;
        currentStep.ExecutedAt = DateTime.UtcNow;
        currentStep.Comments = comments;
        currentStep.Action = "Reject";

        instance.Status = "Rejected";
        instance.CompletedAt = DateTime.UtcNow;
        instance.CompletedBy = userId;
        instance.Comments = comments;

        await _context.SaveChangesAsync();

        // Başlatana red bildirimi
        await _notificationService.SendNotificationAsync(
            instance.InitiatedBy,
            "Workflow Reddedildi",
            $"{instance.RelatedEntityType} workflow'u reddedildi. Neden: {comments}",
            "Error",
            "Workflow"
        );

        return instance;
    }

    public async Task<WorkflowInstance> DelegateStepAsync(Guid instanceId, string fromUserId, string toUserId, string? comments = null)
    {
        var instance = await _context.WorkflowInstances
            .Include(i => i.StepExecutions)
            .FirstOrDefaultAsync(i => i.Id == instanceId);

        if (instance == null)
            throw new ArgumentException("Workflow instance bulunamadı.");

        var currentStep = instance.StepExecutions
            .FirstOrDefault(s => s.StepName == instance.CurrentStep && s.Status == "Pending");

        if (currentStep == null || currentStep.AssignedTo != fromUserId)
            throw new UnauthorizedAccessException("Bu adımı devretme yetkiniz yok.");

        currentStep.AssignedTo = toUserId;
        currentStep.Comments = $"Devredildi: {comments}";

        await _context.SaveChangesAsync();

        // Yeni onaylayana bildirim
        await _notificationService.SendNotificationAsync(
            toUserId,
            "Onay Görevi Devredildi",
            $"{instance.RelatedEntityType} onay görevi size devredildi.",
            "Info",
            "Workflow"
        );

        return instance;
    }

    public async Task<List<WorkflowInstance>> GetPendingApprovalsAsync(string userId)
    {
        return await _context.WorkflowInstances.AsNoTracking()
            .Include(i => i.WorkflowTemplate)
            .Include(i => i.StepExecutions)
            .Where(i => i.Status == "Running" &&
                       i.StepExecutions.Any(s => s.Status == "Pending" && s.AssignedTo == userId))
            .OrderBy(i => i.InitiatedAt)
            .ToListAsync();
    }

    public async Task<List<WorkflowInstance>> GetWorkflowHistoryAsync(string? entityType = null, string? entityId = null)
    {
        var query = _context.WorkflowInstances.AsNoTracking()
            .Include(i => i.WorkflowTemplate)
            .Include(i => i.StepExecutions);

        if (!string.IsNullOrEmpty(entityType))
            query = query.Where(i => i.RelatedEntityType == entityType);

        if (!string.IsNullOrEmpty(entityId))
            query = query.Where(i => i.RelatedEntityId == entityId);

        return await query.OrderByDescending(i => i.InitiatedAt).ToListAsync();
    }

    public async Task<WorkflowTemplate> CreateWorkflowTemplateAsync(CreateWorkflowTemplateDto dto, string userId)
    {
        var template = new WorkflowTemplate
        {
            Name = dto.Name,
            WorkflowType = dto.WorkflowType,
            Description = dto.Description,
            Steps = JsonSerializer.Serialize(dto.Steps),
            CreatedBy = userId
        };

        _context.WorkflowTemplates.Add(template);
        await _context.SaveChangesAsync();

        return template;
    }

    public async Task<List<WorkflowTemplate>> GetWorkflowTemplatesAsync()
    {
        return await _context.WorkflowTemplates.AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.Name)
            .ToListAsync();
    }

    private string GetFirstStep(string stepsJson)
    {
        var steps = JsonSerializer.Deserialize<List<WorkflowStepDto>>(stepsJson);
        return steps?.FirstOrDefault()?.Name ?? "Step1";
    }

    private WorkflowStepExecution CreateStepExecution(WorkflowInstance instance, string stepsJson)
    {
        var steps = JsonSerializer.Deserialize<List<WorkflowStepDto>>(stepsJson);
        var firstStep = steps?.FirstOrDefault();

        return new WorkflowStepExecution
        {
            WorkflowInstanceId = instance.Id,
            StepName = firstStep?.Name ?? "Step1",
            StepOrder = firstStep?.Order ?? 1,
            Status = "Pending",
            AssignedTo = firstStep?.AssignedTo,
            AssignedAt = DateTime.UtcNow
        };
    }
}

// CariTakip.WebApi/Services/Integration/IEInvoiceService.cs
public interface IEInvoiceService
{
    Task<EInvoice> CreateEInvoiceAsync(Guid belgeId, string userId);
    Task<EInvoice> SendEInvoiceAsync(Guid eInvoiceId, string userId);
    Task<EInvoice> CancelEInvoiceAsync(Guid eInvoiceId, string reason, string userId);
    Task<List<EInvoice>> GetEInvoiceStatusAsync(DateTime? fromDate = null, DateTime? toDate = null);
    Task<byte[]> GetEInvoicePdfAsync(Guid eInvoiceId);
    Task<string> GetEInvoiceXmlAsync(Guid eInvoiceId);
    Task ProcessEInvoiceResponsesAsync(); // Background job için
}

// CariTakip.WebApi/Services/Integration/EInvoiceService.cs
using System.Text;
using System.Xml.Linq;

public class EInvoiceService : IEInvoiceService
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EInvoiceService> _logger;
    private readonly IWebHostEnvironment _environment;

    public EInvoiceService(
        AppDbContext context,
        IConfiguration configuration,
        ILogger<EInvoiceService> logger,
        IWebHostEnvironment environment)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
        _environment = environment;
    }

    public async Task<EInvoice> CreateEInvoiceAsync(Guid belgeId, string userId)
    {
        var belge = await _context.Belgeler.AsNoTracking()
            .Include(b => b.Satirlar)
            .ThenInclude(s => s.Urun)
            .Include(b => b.Satirlar)
            .ThenInclude(s => s.Depo)
            .FirstOrDefaultAsync(b => b.Id == belgeId);

        if (belge == null)
            throw new ArgumentException("Belge bulunamadı.");

        if (belge.BelgeTuru != "Satis")
            throw new InvalidOperationException("Sadece satış belgeleri için e-fatura oluşturulabilir.");

        // Mevcut e-fatura kontrolü
        var existingEInvoice = await _context.EInvoices.AsNoTracking()
            .FirstOrDefaultAsync(e => e.BelgeId == belgeId);

        if (existingEInvoice != null)
            throw new InvalidOperationException("Bu belge için zaten e-fatura oluşturulmuş.");

        var cari = await _context.Cariler.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == belge.CariId);

        if (cari == null)
            throw new ArgumentException("Cari bulunamadı.");

        // E-fatura tipini belirle (VergiNo varsa e-fatura, yoksa e-arşiv)
        var invoiceType = !string.IsNullOrEmpty(cari.VergiNo) ? "EInvoice" : "EArchive";

        var eInvoice = new EInvoice
        {
            BelgeId = belgeId,
            InvoiceNumber = await GenerateInvoiceNumberAsync(invoiceType),
            InvoiceType = invoiceType,
            Status = "Draft",
            UUID = Guid.NewGuid().ToString(),
            CreatedBy = userId
        };

        // XML içeriğini oluştur
        eInvoice.XmlContent = await GenerateEInvoiceXmlAsync(belge, cari, eInvoice);

        _context.EInvoices.Add(eInvoice);
        await _context.SaveChangesAsync();

        _logger.LogInformation("E-fatura oluşturuldu: {InvoiceNumber}", eInvoice.InvoiceNumber);
        return eInvoice;
    }

    public async Task<EInvoice> SendEInvoiceAsync(Guid eInvoiceId, string userId)
    {
        var eInvoice = await _context.EInvoices.FindAsync(eInvoiceId);
        if (eInvoice == null)
            throw new ArgumentException("E-fatura bulunamadı.");

        if (eInvoice.Status != "Draft")
            throw new InvalidOperationException("Sadece taslak e-faturalar gönderilebilir.");

        try
        {
            // GIB entegrasyonu burada yapılacak
            // Şimdilik mock implementation
            await MockGibIntegrationAsync(eInvoice);

            eInvoice.Status = "Sent";
            eInvoice.SentDate = DateTime.UtcNow;
            eInvoice.EInvoiceId = Guid.NewGuid().ToString(); // GIB'den dönen ID

            await _context.SaveChangesAsync();

            _logger.LogInformation("E-fatura gönderildi: {InvoiceNumber}", eInvoice.InvoiceNumber);
            return eInvoice;
        }
        catch (Exception ex)
        {
            eInvoice.Status = "Failed";
            eInvoice.ResponseMessage = ex.Message;
            await _context.SaveChangesAsync();

            _logger.LogError(ex, "E-fatura gönderilemedi: {InvoiceNumber}", eInvoice.InvoiceNumber);
            throw;
        }
    }

    public async Task<EInvoice> CancelEInvoiceAsync(Guid eInvoiceId, string reason, string userId)
    {
        var eInvoice = await _context.EInvoices.FindAsync(eInvoiceId);
        if (eInvoice == null)
            throw new ArgumentException("E-fatura bulunamadı.");

        if (eInvoice.Status != "Sent" && eInvoice.Status != "Accepted")
            throw new InvalidOperationException("Sadece gönderilmiş veya kabul edilmiş e-faturalar iptal edilebilir.");

        try
        {
            // GIB iptal entegrasyonu
            await MockGibCancellationAsync(eInvoice, reason);

            eInvoice.Status = "Cancelled";
            eInvoice.ResponseMessage = $"İptal edildi: {reason}";
            eInvoice.ResponseDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("E-fatura iptal edildi: {InvoiceNumber}", eInvoice.InvoiceNumber);
            return eInvoice;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "E-fatura iptal edilemedi: {InvoiceNumber}", eInvoice.InvoiceNumber);
            throw;
        }
    }

    public async Task<List<EInvoice>> GetEInvoiceStatusAsync(DateTime? fromDate = null, DateTime? toDate = null)
    {
        var query = _context.EInvoices.AsNoTracking();

        if (fromDate.HasValue)
            query = query.Where(e => e.CreatedAt >= fromDate);

        if (toDate.HasValue)
            query = query.Where(e => e.CreatedAt <= toDate);

        return await query.OrderByDescending(e => e.CreatedAt).ToListAsync();
    }

    public async Task<byte[]> GetEInvoicePdfAsync(Guid eInvoiceId)
    {
        var eInvoice = await _context.EInvoices.AsNoTracking()
            .Include(e => e.Belge)
            .FirstOrDefaultAsync(e => e.Id == eInvoiceId);

        if (eInvoice == null)
            throw new ArgumentException("E-fatura bulunamadı.");

        if (!string.IsNullOrEmpty(eInvoice.PdfPath) && File.Exists(eInvoice.PdfPath))
        {
            return await File.ReadAllBytesAsync(eInvoice.PdfPath);
        }

        // PDF oluştur
        var pdfContent = await GenerateEInvoicePdfAsync(eInvoice);

        // Kaydet
        var pdfDir = Path.Combine(_environment.ContentRootPath, "einvoices", "pdf");
        Directory.CreateDirectory(pdfDir);
        var pdfPath = Path.Combine(pdfDir, $"{eInvoice.InvoiceNumber}.pdf");

        await File.WriteAllBytesAsync(pdfPath, pdfContent);

        eInvoice.PdfPath = pdfPath;
        await _context.SaveChangesAsync();

        return pdfContent;
    }

    public async Task<string> GetEInvoiceXmlAsync(Guid eInvoiceId)
    {
        var eInvoice = await _context.EInvoices.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == eInvoiceId);

        return eInvoice?.XmlContent ?? throw new ArgumentException("E-fatura bulunamadı.");
    }

    public async Task ProcessEInvoiceResponsesAsync()
    {
        // Background job - GIB'den gelen yanıtları işle
        var pendingInvoices = await _context.EInvoices
            .Where(e => e.Status == "Sent")
            .ToListAsync();

        foreach (var invoice in pendingInvoices)
        {
            try
            {
                // GIB'den durum sorgusu
                var status = await MockCheckGibStatusAsync(invoice.EInvoiceId!);

                invoice.Status = status.Status;
                invoice.ResponseStatus = status.ResponseStatus;
                invoice.ResponseMessage = status.ResponseMessage;
                invoice.ResponseDate = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "E-fatura durum sorgusu başarısız: {InvoiceId}", invoice.Id);
            }
        }

        if (pendingInvoices.Any())
        {
            await _context.SaveChangesAsync();
        }
    }

    private async Task<string> GenerateInvoiceNumberAsync(string invoiceType)
    {
        var prefix = invoiceType == "EInvoice" ? "EFA" : "EAR";
        var year = DateTime.UtcNow.Year;

        var count = await _context.EInvoices.CountAsync(e =>
            e.InvoiceType == invoiceType &&
            e.CreatedAt.Year == year);

        return $"{prefix}{year}{(count + 1).ToString().PadLeft(8, '0')}";
    }

    private async Task<string> GenerateEInvoiceXmlAsync(Belge belge, Cari cari, EInvoice eInvoice)
    {
        // UBL 2.1 formatında XML oluştur (basit versiyon)
        var xml = new XDocument(
            new XDeclaration("1.0", "UTF-8", null),
            new XElement("Invoice",
                new XAttribute("xmlns", "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2"),
                new XElement("ID", eInvoice.InvoiceNumber),
                new XElement("UUID", eInvoice.UUID),
                new XElement("IssueDate", belge.Tarih.ToString("yyyy-MM-dd")),
                new XElement("InvoiceTypeCode", "SATIS"),
                new XElement("DocumentCurrencyCode", "TRY"),

                // Satıcı bilgileri
                new XElement("AccountingSupplierParty",
                    new XElement("Party",
                        new XElement("PartyName",
                            new XElement("Name", "Şirket Adı") // Config'den gelecek
                        )
                    )
                ),

                // Alıcı bilgileri
                new XElement("AccountingCustomerParty",
                    new XElement("Party",
                        new XElement("PartyName",
                            new XElement("Name", cari.Unvan)
                        )
                    )
                ),

                // Fatura satırları
                new XElement("InvoiceLines",
                    belge.Satirlar.Select((satir, index) =>
                        new XElement("InvoiceLine",
                            new XElement("ID", index + 1),
                            new XElement("InvoicedQuantity", satir.Miktar),
                            new XElement("LineExtensionAmount", satir.Tutar),
                            new XElement("Item",
                                new XElement("Name", satir.Urun.Ad)
                            ),
                            new XElement("Price",
                                new XElement("PriceAmount", satir.BirimFiyat)
                            )
                        )
                    )
                ),

                // Toplam tutarlar
                new XElement("LegalMonetaryTotal",
                    new XElement("TaxExclusiveAmount", belge.ToplamTutar),
                    new XElement("PayableAmount", belge.ToplamTutar)
                )
            )
        );

        return xml.ToString();
    }

    private async Task MockGibIntegrationAsync(EInvoice eInvoice)
    {
        // Mock GIB entegrasyonu - gerçek entegrasyon burada yapılacak
        await Task.Delay(1000); // Simulate API call
        _logger.LogInformation("Mock GIB entegrasyonu: {InvoiceNumber}", eInvoice.InvoiceNumber);
    }

    private async Task MockGibCancellationAsync(EInvoice eInvoice, string reason)
    {
        // Mock iptal işlemi
        await Task.Delay(500);
        _logger.LogInformation("Mock GIB iptal: {InvoiceNumber} - {Reason}", eInvoice.InvoiceNumber, reason);
    }

    private async Task<GibStatusResponse> MockCheckGibStatusAsync(string eInvoiceId)
    {
        // Mock durum kontrolü
        await Task.Delay(200);

        return new GibStatusResponse
        {
            Status = "Accepted",
            ResponseStatus = "SUCCESS",
            ResponseMessage = "Fatura başarıyla kabul edildi"
        };
    }

    private async Task<byte[]> GenerateEInvoicePdfAsync(EInvoice eInvoice)
    {
        // E-fatura PDF'i oluştur (QuestPDF kullanarak)
        return await Task.FromResult(Encoding.UTF8.GetBytes($"E-Fatura PDF: {eInvoice.InvoiceNumber}"));
    }
}

public class GibStatusResponse
{
    public string Status { get; set; } = default!;
    public string? ResponseStatus { get; set; }
    public string? ResponseMessage { get; set; }
}

// CariTakip.WebApi/Services/Mobile/IMobileService.cs
public interface IMobileService
{
    Task<MobileSession> RegisterDeviceAsync(RegisterDeviceDto dto);
    Task UpdateLocationAsync(string userId, string deviceId, decimal latitude, decimal longitude);
    Task SyncOfflineActionsAsync(string userId, string deviceId, List<OfflineActionDto> actions);
    Task<List<OfflineActionDto>> GetPendingSyncActionsAsync(string userId, string deviceId);
    Task<MobileSyncDataDto> GetSyncDataAsync(string userId, DateTime? lastSyncDate = null);
    Task SendPushNotificationAsync(string userId, string title, string message);
    Task<List<MobileSession>> GetActiveSessionsAsync(string? userId = null);
}

// CariTakip.WebApi/Services/Mobile/MobileService.cs
public class MobileService : IMobileService
{
    private readonly AppDbContext _context;
    private readonly ILogger<MobileService> _logger;

    public MobileService(AppDbContext context, ILogger<MobileService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<MobileSession> RegisterDeviceAsync(RegisterDeviceDto dto)
    {
        var existingSession = await _context.MobileSessions
            .FirstOrDefaultAsync(s => s.UserId == dto.UserId && s.DeviceId == dto.DeviceId);

        if (existingSession != null)
        {
            existingSession.DeviceType = dto.DeviceType;
            existingSession.DeviceName = dto.DeviceName;
            existingSession.AppVersion = dto.AppVersion;
            existingSession.PushToken = dto.PushToken;
            existingSession.IsOnline = true;
            existingSession.LastSyncAt = DateTime.UtcNow;
        }
        else
        {
            existingSession = new MobileSession
            {
                UserId = dto.UserId,
                DeviceId = dto.DeviceId,
                DeviceType = dto.DeviceType,
                DeviceName = dto.DeviceName,
                AppVersion = dto.AppVersion,
                PushToken = dto.PushToken,
                IsOnline = true
            };
            _context.MobileSessions.Add(existingSession);
        }

        await _context.SaveChangesAsync();
        return existingSession;
    }

    public async Task UpdateLocationAsync(string userId, string deviceId, decimal latitude, decimal longitude)
    {
        var session = await _context.MobileSessions
            .FirstOrDefaultAsync(s => s.UserId == userId && s.DeviceId == deviceId);

        if (session != null)
        {
            session.Latitude = latitude;
            session.Longitude = longitude;
            session.LastGpsUpdate = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    public async Task SyncOfflineActionsAsync(string userId, string deviceId, List<OfflineActionDto> actions)
    {
        foreach (var actionDto in actions)
        {
            try
            {
                // Offline action'ı kaydet
                var offlineAction = new OfflineAction
                {
                    UserId = userId,
                    DeviceId = deviceId,
                    ActionType = actionDto.ActionType,
                    EntityType = actionDto.EntityType,
                    EntityId = actionDto.EntityId,
                    ActionData = actionDto.ActionData,
                    ActionDate = actionDto.ActionDate
                };

                _context.OfflineActions.Add(offlineAction);

                // Action'ı işle
                await ProcessOfflineActionAsync(offlineAction);

                offlineAction.IsSynced = true;
                offlineAction.SyncedAt = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Offline action işlenemedi: {ActionType}", actionDto.ActionType);

                var failedAction = new OfflineAction
                {
                    UserId = userId,
                    DeviceId = deviceId,
                    ActionType = actionDto.ActionType,
                    EntityType = actionDto.EntityType,
                    EntityId = actionDto.EntityId,
                    ActionData = actionDto.ActionData,
                    ActionDate = actionDto.ActionDate,
                    SyncError = ex.Message,
                    RetryCount = 1
                };
                _context.OfflineActions.Add(failedAction);
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task<List<OfflineActionDto>> GetPendingSyncActionsAsync(string userId, string deviceId)
    {
        var pendingActions = await _context.OfflineActions.AsNoTracking()
            .Where(a => a.UserId == userId && a.DeviceId == deviceId && !a.IsSynced && a.RetryCount < 3)
            .OrderBy(a => a.ActionDate)
            .ToListAsync();

        return pendingActions.Select(a => new OfflineActionDto
        {
            Id = a.Id,
            ActionType = a.ActionType,
            EntityType = a.EntityType,
            EntityId = a.EntityId,
            ActionData = a.ActionData,
            ActionDate = a.ActionDate
        }).ToList();
    }

    public async Task<MobileSyncDataDto> GetSyncDataAsync(string userId, DateTime? lastSyncDate = null)
    {
        lastSyncDate ??= DateTime.UtcNow.AddDays(-30);

        // Değişen verileri getir
        var updatedProducts = await _context.Urunler.AsNoTracking()
            .Where(u => u.CreatedAt > lastSyncDate || (u.UpdatedAt != null && u.UpdatedAt > lastSyncDate))
            .ToListAsync();

        var updatedCustomers = await _context.Cariler.AsNoTracking()
            .Where(c => c.CreatedAt > lastSyncDate || (c.UpdatedAt != null && c.UpdatedAt > lastSyncDate))
            .ToListAsync();

        var recentDocuments = await _context.Belgeler.AsNoTracking()
            .Include(b => b.Satirlar)
            .Where(b => b.Tarih > lastSyncDate)
            .ToListAsync();

        var stockLevels = await _context.StokOzetler.AsNoTracking()
            .Include(s => s.Urun)
            .Include(s => s.Depo)
            .ToListAsync();

        return new MobileSyncDataDto
        {
            LastSyncDate = DateTime.UtcNow,
            Products = updatedProducts,
            Customers = updatedCustomers,
            Documents = recentDocuments,
            StockLevels = stockLevels
        };
    }

    public async Task SendPushNotificationAsync(string userId, string title, string message)
    {
        var sessions = await _context.MobileSessions.AsNoTracking()
            .Where(s => s.UserId == userId && s.IsOnline && !string.IsNullOrEmpty(s.PushToken))
            .ToListAsync();

        foreach (var session in sessions)
        {
            try
            {
                // Push notification gönder (Firebase, APNs, etc.)
                await MockSendPushNotificationAsync(session.PushToken!, title, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Push notification gönderilemedi: {UserId}", userId);
            }
        }
    }

    public async Task<List<MobileSession>> GetActiveSessionsAsync(string? userId = null)
    {
        var query = _context.MobileSessions.AsNoTracking()
            .Where(s => s.IsOnline && s.DeletedAt == null);

        if (!string.IsNullOrEmpty(userId))
            query = query.Where(s => s.UserId == userId);

        return await query.OrderByDescending(s => s.LastSyncAt).ToListAsync();
    }

    private async Task ProcessOfflineActionAsync(OfflineAction action)
    {
        // Offline action'ları işle
        switch (action.ActionType.ToUpper())
        {
            case "CREATE_DOCUMENT":
                // Belge oluştur
                break;
            case "UPDATE_STOCK":
                // Stok güncelle
                break;
            case "CREATE_CUSTOMER":
                // Cari oluştur
                break;
        }

        await Task.CompletedTask;
    }

    private async Task MockSendPushNotificationAsync(string pushToken, string title, string message)
    {
        // Mock push notification
        await Task.Delay(100);
        _logger.LogInformation("Push notification gönderildi: {Token} - {Title}", pushToken, title);
    }
}

// DTO Classes
public class WorkflowStepDto
{
    public string Name { get; set; } = default!;
    public int Order { get; set; }
    public string? AssignedTo { get; set; }
    public string? Description { get; set; }
}

public class CreateWorkflowTemplateDto
{
    public string Name { get; set; } = default!;
    public string WorkflowType { get; set; } = default!;
    public string Description { get; set; } = default!;
    public List<WorkflowStepDto> Steps { get; set; } = new();
}

public class RegisterDeviceDto
{
    public string UserId { get; set; } = default!;
    public string DeviceId { get; set; } = default!;
    public string DeviceType { get; set; } = default!;
    public string? DeviceName { get; set; }
    public string? AppVersion { get; set; }
    public string? PushToken { get; set; }
}

public class OfflineActionDto
{
    public Guid? Id { get; set; }
    public string ActionType { get; set; } = default!;
    public string EntityType { get; set; } = default!;
    public string EntityId { get; set; } = default!;
    public string ActionData { get; set; } = default!;
    public DateTime ActionDate { get; set; }
}

public class MobileSyncDataDto
{
    public DateTime LastSyncDate { get; set; }
    public List<Urun> Products { get; set; } = new();
    public List<Cari> Customers { get; set; } = new();
    public List<Belge> Documents { get; set; } = new();
    public List<StokOzet> StockLevels { get; set; } = new();
}
}