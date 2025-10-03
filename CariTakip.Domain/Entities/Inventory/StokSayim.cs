using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Inventory
{
    public class StokSayim
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string No { get; set; } = default!;
        public Guid? DepoId { get; set; } // Null ise tüm depolar
        public Depo? Depo { get; set; }
        public DateTime SayimTarihi { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Hazirlanıyor"; // Hazirlanıyor, Baslatildi, Tamamlandi
        public string? Aciklama { get; set; }
        public string SayimYapan { get; set; } = default!;
        public DateTime? BaslangicTarihi { get; set; }
        public DateTime? BitisTarihi { get; set; }
        public ICollection<StokSayimDetay> Detaylar { get; set; } = new List<StokSayimDetay>();
    }

    public class StokSayimDetay
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid StokSayimId { get; set; }
        public StokSayim StokSayim { get; set; } = default!;
        public Guid UrunId { get; set; }
        public Urun Urun { get; set; } = default!;
        public Guid DepoId { get; set; }
        public Depo Depo { get; set; } = default!;
        public decimal SistemMiktar { get; set; } // Sistemdeki miktar
        public decimal? SayimMiktar { get; set; } // Sayılan miktar
        public decimal? Fark { get; set; } // Fark
        public string? SayimNotu { get; set; }
        public bool IsProcessed { get; set; } = false; // Fark işlendi mi
        public DateTime? SayimTarihi { get; set; }
    }

}
