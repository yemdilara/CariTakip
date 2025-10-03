using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Inventory;

public class CreateStokTransferDto
{
    public Guid UrunId { get; set; }
    public Guid KaynakDepoId { get; set; }
    public Guid HedefDepoId { get; set; }
    public decimal Miktar { get; set; }
    public string? Aciklama { get; set; }
}

public class CreateStokSayimDto
{
    public Guid? DepoId { get; set; } // Null ise tüm depolar
    public string? Aciklama { get; set; }
}

public class SetMinMaxDto
{
    public Guid UrunId { get; set; }
    public Guid DepoId { get; set; }
    public decimal MinimumStok { get; set; }
    public decimal MaksimumStok { get; set; }
    public decimal? GuvenlikStoku { get; set; }
    public decimal? SiparisMiktari { get; set; }
    public bool OtomatikSiparisAktif { get; set; } = false;
}

public class AutoOrderSuggestionDto
{
    public Guid UrunId { get; set; }
    public string UrunKod { get; set; } = default!;
    public string UrunAd { get; set; } = default!;
    public Guid DepoId { get; set; }
    public string DepoAd { get; set; } = default!;
    public decimal MevcutMiktar { get; set; }
    public decimal MinimumStok { get; set; }
    public decimal OnerileEnMiktar { get; set; }
    public decimal? GuvenlikStoku { get; set; }
    public decimal EstimatedCost { get; set; }
}

public class ABCAnalysisDto
{
    public Guid UrunId { get; set; }
    public string UrunKod { get; set; } = default!;
    public string UrunAd { get; set; } = default!;
    public decimal ToplamTutar { get; set; }
    public decimal ToplamMiktar { get; set; }
    public decimal RevenuePercentage { get; set; }
    public decimal CumulativePercentage { get; set; }
    public string Category { get; set; } = default!; // A, B, C
}

public class StockMovementDto
{
    public DateTime Tarih { get; set; }
    public string DepoAd { get; set; } = default!;
    public string IslemTuru { get; set; } = default!;
    public decimal Miktar { get; set; }
    public decimal? BirimFiyat { get; set; }
    public string? Aciklama { get; set; }
    public decimal RunningBalance { get; set; }
}

public class DemandForecastDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal ForecastAmount { get; set; }
    public decimal ConfidenceLevel { get; set; }
    public string Method { get; set; } = default!;
    public string MonthName => new DateTime(Year, Month, 1).ToString("MMM yyyy");
}