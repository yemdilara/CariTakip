using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs;

public class BelgeSatirCreateDto
{
    public Guid UrunId { get; set; }
    public Guid DepoId { get; set; }
    public decimal Miktar { get; set; }
    public decimal BirimFiyat { get; set; }
}

public class BelgeCreateDto
{
    public string BelgeTuru { get; set; } = default!; // "Satis" | "Alis"
    public Guid CariId { get; set; }
    public DateTime? Tarih { get; set; }
    public string? Aciklama { get; set; }
    public List<BelgeSatirCreateDto> Satirlar { get; set; } = new();
}

public record BelgeSatirDto(Guid Id, Guid UrunId, Guid DepoId, decimal Miktar, decimal BirimFiyat, decimal Tutar);
public record BelgeDto(Guid Id, string No, string BelgeTuru, Guid CariId, DateTime Tarih, string? Aciklama, decimal ToplamTutar, IReadOnlyList<BelgeSatirDto> Satirlar);
