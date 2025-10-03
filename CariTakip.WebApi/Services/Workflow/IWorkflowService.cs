using CariTakip.Domain.Entities.Workflow;
using CariTakip.WebApi.Services.Workflow;

namespace CariTakip.WebApi.Services
{

    public interface IWorkflowService
    {
        Task<WorkflowInstance> StartWorkflowAsync(string templateId, string entityType, string entityId, string userId);
        Task<WorkflowInstance> ApproveStepAsync(Guid instanceId, string userId, string? comments = null);
        Task<WorkflowInstance> RejectStepAsync(Guid instanceId, string userId, string comments);
        Task<WorkflowInstance> DelegateStepAsync(Guid instanceId, string fromUserId, string toUserId, string? comments = null);
        Task<List<WorkflowInstance>> GetPendingApprovalsAsync(string userId);
        Task<List<WorkflowInstance>> GetWorkflowHistoryAsync(string? entityType = null, string? entityId = null);
        Task<WorkflowTemplate> CreateWorkflowTemplateAsync(CreateWorkflowTemplateDto dto, string userId);
        Task<List<WorkflowTemplate>> GetWorkflowTemplatesAsync();
    }
}
