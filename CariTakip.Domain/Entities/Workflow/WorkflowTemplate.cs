using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Workflow
{
    public class WorkflowTemplate
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = default!;
        public string WorkflowType { get; set; } = default!; // BelgeOnay, StokTransfer, etc.
        public string Description { get; set; } = default!;
        public string Steps { get; set; } = default!; // JSON workflow steps
        public bool IsActive { get; set; } = true;
        public string CreatedBy { get; set; } = default!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public ICollection<WorkflowInstance> Instances { get; set; } = new List<WorkflowInstance>();
    }

    public class WorkflowInstance
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid WorkflowTemplateId { get; set; }
        public WorkflowTemplate WorkflowTemplate { get; set; } = default!;
        public string RelatedEntityType { get; set; } = default!; // Belge, StokTransfer
        public string RelatedEntityId { get; set; } = default!;
        public string CurrentStep { get; set; } = default!;
        public string Status { get; set; } = "Running"; // Running, Completed, Rejected, Cancelled
        public string InitiatedBy { get; set; } = default!;
        public DateTime InitiatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }
        public string? CompletedBy { get; set; }
        public string? Comments { get; set; }
        public ICollection<WorkflowStepExecution> StepExecutions { get; set; } = new List<WorkflowStepExecution>();
    }

    public class WorkflowStepExecution
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid WorkflowInstanceId { get; set; }
        public WorkflowInstance WorkflowInstance { get; set; } = default!;
        public string StepName { get; set; } = default!;
        public int StepOrder { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, InProgress, Approved, Rejected
        public string? AssignedTo { get; set; }
        public DateTime? AssignedAt { get; set; }
        public string? ExecutedBy { get; set; }
        public DateTime? ExecutedAt { get; set; }
        public string? Comments { get; set; }
        public string? Action { get; set; } // Approve, Reject, Delegate
    }
}
