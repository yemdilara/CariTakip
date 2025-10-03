using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Tenant
{
    public class Tenant
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = default!;
        public string Code { get; set; } = default!; // Unique tenant code
        public string DatabaseName { get; set; } = default!;
        public string? ConnectionString { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? SubscriptionStartDate { get; set; }
        public DateTime? SubscriptionEndDate { get; set; }
        public string SubscriptionPlan { get; set; } = "Basic"; // Basic, Premium, Enterprise
        public int MaxUsers { get; set; } = 5;
        public int MaxRecords { get; set; } = 10000;
        public string? LogoPath { get; set; }
        public string? Settings { get; set; } // JSON settings
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public ICollection<TenantUser> Users { get; set; } = new List<TenantUser>();
    }

    public class TenantUser
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public Tenant Tenant { get; set; } = default!;
        public string UserId { get; set; } = default!;
        public string Role { get; set; } = default!; // Admin, User, Viewer
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? Permissions { get; set; } // JSON permissions
    }
}
