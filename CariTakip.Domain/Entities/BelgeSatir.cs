using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities;

public class BelgeSatir
{
    public Guid Id { get; set; }

    public Guid BelgeId { get; set; }
    public Belge Belge { get; set; } = default!;

    public Guid UrunId { get; set; }
    public Urun Urun { get; set; } = default!;

    public Guid DepoId { get; set; }
    public Depo Depo { get; set; } = default!;

    public decimal Miktar { get; set; }
    public decimal BirimFiyat { get; set; }
    public decimal Tutar { get; set; }
}


