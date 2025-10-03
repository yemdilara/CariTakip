using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Mobile
{
    public class MobileSession
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string UserId { get; set; } = default!;
        public string DeviceId { get; set; } = default!;
        public string DeviceType { get; set; } = default!; // Android, iOS, WebApp
        public string? DeviceName { get; set; }
        public string? AppVersion { get; set; }
        public string? PushToken { get; set; } // For push notifications
        public bool IsOnline { get; set; } = true;
        public DateTime LastSyncAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastGpsUpdate { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? DeletedAt { get; set; }
    }
}
