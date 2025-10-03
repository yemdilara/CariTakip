using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Inventory
{
    public class StokTransfer
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string No { get; set; } = default!;
        public Guid UrunId { get; set; }
        public Urun Urun { get; set; } = default!;
        public Guid KaynakDepoId { get; set; }
        public Depo KaynakDepo { get; set; } = default!;
        public Guid HedefDepoId { get; set; }
        public Depo HedefDepo { get; set; } = default!;
        public decimal Miktar { get; set; }
        public DateTime TransferTarihi { get; set; } = DateTime.UtcNow;
        public string? Aciklama { get; set; }
        public string Status { get; set; } = "Bekliyor"; // Bekliyor, Onaylandi, Reddedildi, Tamamlandi
        public string? OnaylayanKullanici { get; set; }
        public DateTime? OnayTarihi { get; set; }
        public string TalepEden { get; set; } = default!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
