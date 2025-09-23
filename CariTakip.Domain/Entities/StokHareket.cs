using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities;

public class StokHareket
{
    public Guid Id { get; set; }
    public Guid UrunId { get; set; }
    public Guid DepoId { get; set; }

    public DateTime Tarih { get; set; } = DateTime.UtcNow;
    /// <summary> "Giris" veya "Cikis" </summary>
    public string IslemTuru { get; set; } = default!;
    public decimal Miktar { get; set; }
    public decimal? BirimFiyat { get; set; } 
    public string? Aciklama { get; set; }
}
