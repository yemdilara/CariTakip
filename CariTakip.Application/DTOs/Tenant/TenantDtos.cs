using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Tenant
{
    public class CreateTenantDto
    {
        public string Name { get; set; } = default!;
        public string Code { get; set; } = default!;
        public string SubscriptionPlan { get; set; } = "Basic";
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public object? Settings { get; set; }
    }

    public class UpdateTenantDto
    {
        public string Name { get; set; } = default!;
        public string SubscriptionPlan { get; set; } = default!;
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public object? Settings { get; set; }
    }

    public class TenantUsageDto
    {
        public Guid TenantId { get; set; }
        public string TenantName { get; set; } = default!;
        public string SubscriptionPlan { get; set; } = default!;
        public int CurrentUsers { get; set; }
        public int MaxUsers { get; set; }
        public int CurrentRecords { get; set; }
        public int MaxRecords { get; set; }
        public DateTime? SubscriptionStartDate { get; set; }
        public DateTime? SubscriptionEndDate { get; set; }
        public bool IsActive { get; set; }
    }
}
