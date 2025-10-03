
using CariTakip.Infrastructure.Data;
using CariTakip.Domain.Entities;
using CariTakip.Application.DTOs.Dashboard;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using CariTakip.WebApi.Services;

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _context;
    private readonly ICacheService _cache;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(AppDbContext context, ICacheService cache, ILogger<DashboardService> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(string userId, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var cacheKey = $"dashboard_summary_{userId}_{fromDate?.ToString("yyyyMMdd") ?? "null"}_{toDate?.ToString("yyyyMMdd") ?? "null"}";
        var cached = await _cache.GetAsync<DashboardSummaryDto>(cacheKey);
        if (cached != null) return cached;

        fromDate ??= DateTime.UtcNow.AddMonths(-1);
        toDate ??= DateTime.UtcNow;

        var summary = new DashboardSummaryDto();

        // Toplam satış
        var salesData = await _context.Belgeler.AsNoTracking()
            .Where(b => b.BelgeTuru == "Satis" && b.Tarih >= fromDate && b.Tarih <= toDate)
            .GroupBy(b => 1)
            .Select(g => new
            {
                TotalSales = g.Sum(b => b.ToplamTutar),
                TotalCount = g.Count(),
                AverageSale = g.Average(b => b.ToplamTutar)
            })
            .FirstOrDefaultAsync();

        summary.TotalSales = salesData?.TotalSales ?? 0;
        summary.TotalSalesCount = salesData?.TotalCount ?? 0;
        summary.AverageSale = salesData?.AverageSale ?? 0;

        // Toplam alış
        var purchaseTotal = await _context.Belgeler.AsNoTracking()
            .Where(b => b.BelgeTuru == "Alis" && b.Tarih >= fromDate && b.Tarih <= toDate)
            .SumAsync(b => b.ToplamTutar);

        summary.TotalPurchases = purchaseTotal;

        // Toplam cari sayısı
        summary.TotalCustomers = await _context.Cariler.AsNoTracking().CountAsync();

        // Aktif ürün sayısı
        summary.TotalActiveProducts = await _context.Urunler.AsNoTracking()
            .CountAsync(u => u.Aktif);

        // Toplam stok değeri
        var stockValue = await _context.StokOzetler.AsNoTracking()
            .SumAsync(s => s.Miktar * s.OrtalamaMaliyet);

        summary.TotalStockValue = stockValue;

        // Kritik stok uyarıları
        summary.CriticalStockCount = await GetCriticalStockCount();

        // Ödeme bekleyen belgeler
        var pendingPayments = await _context.CariHareketler.AsNoTracking()
            .Where(h => h.IslemTuru == "Borç")
            .SumAsync(h => h.Tutar);

        var receivedPayments = await _context.CariHareketler.AsNoTracking()
            .Where(h => h.IslemTuru == "Alacak")
            .SumAsync(h => h.Tutar);

        summary.PendingPayments = pendingPayments - receivedPayments;

        // Geçen dönemle karşılaştırma
        var previousFromDate = fromDate.Value.AddMonths(-1);
        var previousToDate = fromDate.Value.AddDays(-1);

        var previousSales = await _context.Belgeler.AsNoTracking()
            .Where(b => b.BelgeTuru == "Satis" && b.Tarih >= previousFromDate && b.Tarih <= previousToDate)
            .SumAsync(b => b.ToplamTutar);

        summary.SalesGrowthPercent = previousSales == 0 ? 0 :
            Math.Round(((summary.TotalSales - previousSales) / previousSales) * 100, 2);

        await _cache.SetAsync(cacheKey, summary, TimeSpan.FromMinutes(15));
        return summary;
    }

    public async Task<List<SalesChartDto>> GetSalesChartDataAsync(string period = "monthly", int count = 12)
    {
        var cacheKey = $"sales_chart_{period}_{count}";
        var cached = await _cache.GetAsync<List<SalesChartDto>>(cacheKey);
        if (cached != null) return cached;

        var data = new List<SalesChartDto>();
        var currentDate = DateTime.UtcNow.Date;

        for (int i = count - 1; i >= 0; i--)
        {
            DateTime fromDate, toDate;
            string label;

            switch (period.ToLower())
            {
                case "daily":
                    fromDate = currentDate.AddDays(-i);
                    toDate = fromDate.AddDays(1).AddTicks(-1);
                    label = fromDate.ToString("dd MMM");
                    break;
                case "weekly":
                    fromDate = currentDate.AddDays(-(i * 7));
                    toDate = fromDate.AddDays(7).AddTicks(-1);
                    label = $"Hafta {fromDate.ToString("dd MMM")}";
                    break;
                case "yearly":
                    fromDate = new DateTime(currentDate.Year - i, 1, 1);
                    toDate = fromDate.AddYears(1).AddTicks(-1);
                    label = fromDate.Year.ToString();
                    break;
                default: // monthly
                    fromDate = new DateTime(currentDate.Year, currentDate.Month, 1).AddMonths(-i);
                    toDate = fromDate.AddMonths(1).AddTicks(-1);
                    label = fromDate.ToString("MMM yyyy");
                    break;
            }

            var salesData = await _context.Belgeler.AsNoTracking()
                .Where(b => b.BelgeTuru == "Satis" && b.Tarih >= fromDate && b.Tarih <= toDate)
                .GroupBy(b => 1)
                .Select(g => new
                {
                    Sales = g.Sum(b => b.ToplamTutar),
                    Count = g.Count()
                })
                .FirstOrDefaultAsync();

            var purchaseData = await _context.Belgeler.AsNoTracking()
                .Where(b => b.BelgeTuru == "Alis" && b.Tarih >= fromDate && b.Tarih <= toDate)
                .SumAsync(b => b.ToplamTutar);

            data.Add(new SalesChartDto
            {
                Period = label,
                Sales = salesData?.Sales ?? 0,
                Purchases = purchaseData,
                OrderCount = salesData?.Count ?? 0,
                Date = fromDate
            });
        }

        await _cache.SetAsync(cacheKey, data, TimeSpan.FromHours(1));
        return data;
    }

    public async Task<List<TopProductDto>> GetTopProductsAsync(int count = 10, string period = "monthly")
    {
        var cacheKey = $"top_products_{count}_{period}";
        var cached = await _cache.GetAsync<List<TopProductDto>>(cacheKey);
        if (cached != null) return cached;

        var fromDate = period.ToLower() switch
        {
            "weekly" => DateTime.UtcNow.AddDays(-7),
            "yearly" => DateTime.UtcNow.AddYears(-1),
            _ => DateTime.UtcNow.AddMonths(-1)
        };

        var topProducts = await _context.BelgeSatirlar.AsNoTracking()
            .Include(bs => bs.Belge)
            .Include(bs => bs.Urun)
            .Where(bs => bs.Belge.BelgeTuru == "Satis" && bs.Belge.Tarih >= fromDate)
            .GroupBy(bs => new { bs.UrunId, bs.Urun.Kod, bs.Urun.Ad, bs.Urun.Birim })
            .Select(g => new TopProductDto
            {
                UrunId = g.Key.UrunId,
                UrunKod = g.Key.Kod,
                UrunAd = g.Key.Ad,
                Birim = g.Key.Birim,
                ToplamMiktar = g.Sum(bs => bs.Miktar),
                ToplamTutar = g.Sum(bs => bs.Tutar),
                OrtalamaBirimFiyat = g.Average(bs => bs.BirimFiyat),
                SatisSayisi = g.Count()
            })
            .OrderByDescending(p => p.ToplamTutar)
            .Take(count)
            .ToListAsync();

        await _cache.SetAsync(cacheKey, topProducts, TimeSpan.FromHours(2));
        return topProducts;
    }

    public async Task<List<StockAlertDto>> GetStockAlertsAsync()
    {
        var cacheKey = "stock_alerts";
        var cached = await _cache.GetAsync<List<StockAlertDto>>(cacheKey);
        if (cached != null) return cached;

        // Min/Max stok kurallarına göre uyarılar
        var alerts = await (from stokOzet in _context.StokOzetler.AsNoTracking()
                            join minMax in _context.StokMinMax.AsNoTracking()
                            on new { stokOzet.UrunId, stokOzet.DepoId } equals new { minMax.UrunId, minMax.DepoId }
                            join urun in _context.Urunler.AsNoTracking()
                            on stokOzet.UrunId equals urun.Id
                            join depo in _context.Depolar.AsNoTracking()
                            on stokOzet.DepoId equals depo.Id
                            where stokOzet.Miktar <= minMax.MinimumStok || stokOzet.Miktar >= minMax.MaksimumStok
                            select new StockAlertDto
                            {
                                UrunId = stokOzet.UrunId,
                                UrunKod = urun.Kod,
                                UrunAd = urun.Ad,
                                DepoId = stokOzet.DepoId,
                                DepoAd = depo.Ad,
                                MevcutMiktar = stokOzet.Miktar,
                                MinimumStok = minMax.MinimumStok,
                                MaksimumStok = minMax.MaksimumStok,
                                AlertType = stokOzet.Miktar <= minMax.MinimumStok ? "Kritik Düşük" : "Fazla Stok",
                                Birim = urun.Birim
                            }).ToListAsync();

        // Sıfır stok uyarıları
        var zeroStockAlerts = await (from stokOzet in _context.StokOzetler.AsNoTracking()
                                     join urun in _context.Urunler.AsNoTracking()
                                     on stokOzet.UrunId equals urun.Id
                                     join depo in _context.Depolar.AsNoTracking()
                                     on stokOzet.DepoId equals depo.Id
                                         where stokOzet.Miktar <= 0 && urun.Aktif
                                         select new StockAlertDto
                                         {
                                             UrunId = stokOzet.UrunId,
                                             UrunKod = urun.Kod,
                                             UrunAd = urun.Ad,
                                             DepoId = stokOzet.DepoId,
                                             DepoAd = depo.Ad,
                                             MevcutMiktar = stokOzet.Miktar,
                                             MinimumStok = 0,
                                             MaksimumStok = 0,
                                             AlertType = "Stok Yok",
                                             Birim = urun.Birim
                                         }).ToListAsync();

            alerts.AddRange(zeroStockAlerts);
            alerts = alerts.OrderBy(a => a.AlertType).ThenBy(a => a.UrunAd).ToList();

            await _cache.SetAsync(cacheKey, alerts, TimeSpan.FromMinutes(10));
            return alerts;
        }

        public async Task<CashFlowDto> GetCashFlowAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            fromDate ??= DateTime.UtcNow.AddMonths(-12);
            toDate ??= DateTime.UtcNow;

            var cacheKey = $"cash_flow_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}";
            var cached = await _cache.GetAsync<CashFlowDto>(cacheKey);
            if (cached != null) return cached;

            // Aylık nakit akışı
            var monthlyFlow = await _context.CariHareketler.AsNoTracking()
                .Where(h => h.Tarih >= fromDate && h.Tarih <= toDate)
                .GroupBy(h => new { h.Tarih.Year, h.Tarih.Month })
                .Select(g => new MonthlyCashFlowDto
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Girisler = g.Where(h => h.IslemTuru == "Alacak").Sum(h => h.Tutar),
                    Cikislar = g.Where(h => h.IslemTuru == "Borç").Sum(h => h.Tutar),
                    Net = g.Where(h => h.IslemTuru == "Alacak").Sum(h => h.Tutar) -
                          g.Where(h => h.IslemTuru == "Borç").Sum(h => h.Tutar)
                })
                .OrderBy(m => m.Year).ThenBy(m => m.Month)
                .ToListAsync();

            // Toplam bakiye
            var totalBalance = await _context.CariHareketler.AsNoTracking()
                .Where(h => h.Tarih <= toDate)
                .GroupBy(h => h.IslemTuru)
                .Select(g => new { IslemTuru = g.Key, Toplam = g.Sum(h => h.Tutar) })
                .ToListAsync();

            var totalReceivables = totalBalance.FirstOrDefault(t => t.IslemTuru == "Alacak")?.Toplam ?? 0;
            var totalPayables = totalBalance.FirstOrDefault(t => t.IslemTuru == "Borç")?.Toplam ?? 0;

            var cashFlow = new CashFlowDto
            {
                MonthlyFlow = monthlyFlow,
                TotalReceivables = totalReceivables,
                TotalPayables = totalPayables,
                NetBalance = totalReceivables - totalPayables,
                FromDate = fromDate.Value,
                ToDate = toDate.Value
            };

            await _cache.SetAsync(cacheKey, cashFlow, TimeSpan.FromHours(1));
            return cashFlow;
        }

        public async Task<List<DashboardWidget>> GetUserWidgetsAsync(string userId)
        {
            return await _context.DashboardWidgets.AsNoTracking()
                .Where(w => w.UserId == userId && w.IsActive)
                .OrderBy(w => w.Position)
                .ToListAsync();
        }

        public async Task<DashboardWidget> SaveWidgetAsync(string userId, CreateWidgetDto dto)
        {
            var widget = new DashboardWidget
            {
                UserId = userId,
                WidgetType = dto.WidgetType,
                Title = dto.Title,
                Position = dto.Position,
                Width = dto.Width,
                Height = dto.Height,
                Configuration = dto.Configuration != null ? JsonSerializer.Serialize(dto.Configuration) : null
            };

            _context.DashboardWidgets.Add(widget);
            await _context.SaveChangesAsync();

            return widget;
        }

        public async Task DeleteWidgetAsync(string userId, Guid widgetId)
        {
            var widget = await _context.DashboardWidgets
                .FirstOrDefaultAsync(w => w.Id == widgetId && w.UserId == userId);

            if (widget != null)
            {
                _context.DashboardWidgets.Remove(widget);
                await _context.SaveChangesAsync();
            }
        }

        public async Task UpdateWidgetPositionAsync(string userId, List<UpdateWidgetPositionDto> positions)
        {
            foreach (var pos in positions)
            {
                var widget = await _context.DashboardWidgets
                    .FirstOrDefaultAsync(w => w.Id == pos.WidgetId && w.UserId == userId);

                if (widget != null)
                {
                    widget.Position = pos.Position;
                    widget.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task<int> GetCriticalStockCount()
        {
            return await (from stokOzet in _context.StokOzetler.AsNoTracking()
                          join minMax in _context.StokMinMax.AsNoTracking()
                          on new { stokOzet.UrunId, stokOzet.DepoId } equals new { minMax.UrunId, minMax.DepoId }
                          where stokOzet.Miktar <= minMax.MinimumStok
                          select stokOzet).CountAsync();
        }
    }
}