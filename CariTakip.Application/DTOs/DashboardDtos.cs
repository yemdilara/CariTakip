using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Dashboard;

public class DashboardSummaryDto
{
    public decimal TotalSales { get; set; }
    public int TotalSalesCount { get; set; }
    public decimal AverageSale { get; set; }
    public decimal TotalPurchases { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalActiveProducts { get; set; }
    public decimal TotalStockValue { get; set; }
    public int CriticalStockCount { get; set; }
    public decimal PendingPayments { get; set; }
    public decimal SalesGrowthPercent { get; set; }
}

public class SalesChartDto
{
    public string Period { get; set; } = default!;
    public decimal Sales { get; set; }
    public decimal Purchases { get; set; }
    public int OrderCount { get; set; }
    public DateTime Date { get; set; }
}

public class TopProductDto
{
    public Guid UrunId { get; set; }
    public string UrunKod { get; set; } = default!;
    public string UrunAd { get; set; } = default!;
    public string Birim { get; set; } = default!;
    public decimal ToplamMiktar { get; set; }
    public decimal ToplamTutar { get; set; }
    public decimal OrtalamaBirimFiyat { get; set; }
    public int SatisSayisi { get; set; }
}

public class StockAlertDto
{
    public Guid UrunId { get; set; }
    public string UrunKod { get; set; } = default!;
    public string UrunAd { get; set; } = default!;
    public Guid DepoId { get; set; }
    public string DepoAd { get; set; } = default!;
    public decimal MevcutMiktar { get; set; }
    public decimal MinimumStok { get; set; }
    public decimal MaksimumStok { get; set; }
    public string AlertType { get; set; } = default!; // "Kritik Düşük", "Fazla Stok", "Stok Yok"
    public string Birim { get; set; } = default!;
}

public class CashFlowDto
{
    public List<MonthlyCashFlowDto> MonthlyFlow { get; set; } = new();
    public decimal TotalReceivables { get; set; }
    public decimal TotalPayables { get; set; }
    public decimal NetBalance { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
}

public class MonthlyCashFlowDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal Girisler { get; set; }
    public decimal Cikislar { get; set; }
    public decimal Net { get; set; }
    public string MonthName => new DateTime(Year, Month, 1).ToString("MMM yyyy");
}

public class CreateWidgetDto
{
    public string WidgetType { get; set; } = default!;
    public string Title { get; set; } = default!;
    public int Position { get; set; }
    public int Width { get; set; } = 4;
    public int Height { get; set; } = 3;
    public object? Configuration { get; set; }
}

public class UpdateWidgetPositionDto
{
    public Guid WidgetId { get; set; }
    public int Position { get; set; }
}