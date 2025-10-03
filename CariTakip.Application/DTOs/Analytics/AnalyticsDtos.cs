using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Analytics;

public class SalesAnalyticsDto
{
    public DateTime Period { get; set; }
    public decimal TotalSales { get; set; }
    public decimal TotalCost { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal GrossProfitMargin { get; set; }
    public int OrderCount { get; set; }
    public decimal AverageOrderValue { get; set; }
}

public class ProductPerformanceDto
{
    public Guid UrunId { get; set; }
    public string UrunKod { get; set; } = default!;
    public string UrunAd { get; set; } = default!;
    public decimal SalesAmount { get; set; }
    public decimal SalesQuantity { get; set; }
    public decimal CostAmount { get; set; }
    public decimal ProfitAmount { get; set; }
    public decimal ProfitMargin { get; set; }
    public int SalesFrequency { get; set; }
    public decimal MarketShare { get; set; }
}

public class CustomerAnalyticsDto
{
    public Guid CariId { get; set; }
    public string CariUnvan { get; set; } = default!;
    public decimal TotalSales { get; set; }
    public decimal TotalProfit { get; set; }
    public int OrderCount { get; set; }
    public decimal AverageOrderValue { get; set; }
    public DateTime LastOrderDate { get; set; }
    public int DaysSinceLastOrder { get; set; }
    public string CustomerSegment { get; set; } = default!; // VIP, Regular, New
}

public class SeasonalAnalysisDto
{
    public int Month { get; set; }
    public string MonthName { get; set; } = default!;
    public decimal AverageSales { get; set; }
    public decimal SeasonalIndex { get; set; }
    public string Trend { get; set; } = default!; // Increasing, Decreasing, Stable
}