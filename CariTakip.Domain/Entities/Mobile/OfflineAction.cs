using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Mobile
{
    public class OfflineAction
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string UserId { get; set; } = default!;
        public string DeviceId { get; set; } = default!;
        public string ActionType { get; set; } = default!; // CREATE, UPDATE, DELETE
        public string EntityType { get; set; } = default!; // Belge, StokHareket
        public string EntityId { get; set; } = default!;
        public string ActionData { get; set; } = default!; // JSON data
        public DateTime ActionDate { get; set; } = DateTime.UtcNow;
        public bool IsSynced { get; set; } = false;
        public DateTime? SyncedAt { get; set; }
        public string? SyncError { get; set; }
        public int RetryCount { get; set; } = 0;
    }
}
