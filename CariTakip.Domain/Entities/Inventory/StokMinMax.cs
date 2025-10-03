using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Inventory
{
    public class StokMinMax
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UrunId { get; set; }
        public Urun Urun { get; set; } = default!;
        public Guid DepoId { get; set; }
        public Depo Depo { get; set; } = default!;
        public decimal MinimumStok { get; set; }
        public decimal MaksimumStok { get; set; }
        public decimal? GuvenlikStoku { get; set; }
        public decimal? SiparisMiktari { get; set; } // Otomatik sipariş miktarı
        public bool OtomatikSiparisAktif { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public string CreatedBy { get; set; } = default!;
        public string? UpdatedBy { get; set; }
    }
}
