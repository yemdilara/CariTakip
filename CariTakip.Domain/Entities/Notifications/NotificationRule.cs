using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Notifications
{
    public class NotificationRule
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = default!;
        public string RuleType { get; set; } = default!; // StockLevel, PaymentDue, SalesTarget
        public string Conditions { get; set; } = default!; // JSON conditions
        public string Recipients { get; set; } = default!; // JSON user IDs or emails
        public bool EmailEnabled { get; set; } = false;
        public bool SmsEnabled { get; set; } = false;
        public bool InAppEnabled { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public DateTime? LastTriggered { get; set; }
        public int TriggerCount { get; set; } = 0;
        public string CreatedBy { get; set; } = default!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
