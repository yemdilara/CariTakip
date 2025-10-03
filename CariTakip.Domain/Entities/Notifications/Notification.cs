using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Notifications
{
    public class Notification
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string UserId { get; set; } = default!;
        public string Title { get; set; } = default!;
        public string Message { get; set; } = default!;
        public string Type { get; set; } = default!; // Info, Warning, Error, Success
        public string? Category { get; set; } // Stock, Sales, Payment, System
        public string? RelatedEntityType { get; set; } // Urun, Cari, Belge
        public string? RelatedEntityId { get; set; }
        public bool IsRead { get; set; } = false;
        public bool IsSystem { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReadAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public string? ActionUrl { get; set; }
        public string? ActionText { get; set; }
    }
}
