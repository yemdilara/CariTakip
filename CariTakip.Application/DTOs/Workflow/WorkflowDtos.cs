using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Workflow;

public class WorkflowInstanceDto
{
    public Guid Id { get; set; }
    public string WorkflowName { get; set; } = default!;
    public string RelatedEntityType { get; set; } = default!;
    public string RelatedEntityId { get; set; } = default!;
    public string CurrentStep { get; set; } = default!;
    public string Status { get; set; } = default!;
    public string InitiatedBy { get; set; } = default!;
    public DateTime InitiatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<WorkflowStepExecutionDto> Steps { get; set; } = new();
}

public class WorkflowStepExecutionDto
{
    public Guid Id { get; set; }
    public string StepName { get; set; } = default!;
    public int StepOrder { get; set; }
    public string Status { get; set; } = default!;
    public string? AssignedTo { get; set; }
    public DateTime? AssignedAt { get; set; }
    public string? ExecutedBy { get; set; }
    public DateTime? ExecutedAt { get; set; }
    public string? Comments { get; set; }
    public string? Action { get; set; }
}

public class ApproveStepDto
{
    public string? Comments { get; set; }
}

public class RejectStepDto
{
    public string Comments { get; set; } = default!;
}

public class DelegateStepDto
{
    public string ToUserId { get; set; } = default!;
    public string? Comments { get; set; }
}

