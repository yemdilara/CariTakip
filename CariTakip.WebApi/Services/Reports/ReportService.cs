using CariTakip.Domain.Entities.Dashboard;
using CariTakip.Domain.Entities.Reports;
using CariTakip.Domain.Entities;
using CariTakip.Infrastructure.Data;
using CariTakip.WebApi.Services.Reports;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Drawing;
using System.Reflection.Metadata;
using System.Text.Json;

public class ReportService : IReportService
{
    private readonly AppDbContext _context;
    private readonly ILogger<ReportService> _logger;
    private readonly IWebHostEnvironment _environment;

    public ReportService(AppDbContext context, ILogger<ReportService> logger, IWebHostEnvironment environment)
    {
        _context = context;
        _logger = logger;
        _environment = environment;
    }

    public async Task<byte[]> GenerateSalesReportAsync(SalesReportDto parameters)
    {
        var query = _context.Belgeler.AsNoTracking()
            .Include(b => b.Satirlar)
            .ThenInclude(s => s.Urun)
            .Where(b => b.BelgeTuru == "Satis");

        if (parameters.FromDate.HasValue)
            query = query.Where(b => b.Tarih >= parameters.FromDate);

        if (parameters.ToDate.HasValue)
            query = query.Where(b => b.Tarih <= parameters.ToDate);

        if (parameters.CariId.HasValue)
            query = query.Where(b => b.CariId == parameters.CariId);

        var belgeler = await query.OrderByDescending(b => b.Tarih).ToListAsync();

        if (parameters.Format.ToUpper() == "EXCEL")
        {
            return GenerateSalesExcel(belgeler, parameters);
        }
        else
        {
            return GenerateSalesPdf(belgeler, parameters);
        }
    }

    public async Task<byte[]> GenerateStockReportAsync(StockReportDto parameters)
    {
        var query = _context.StokOzetler.AsNoTracking()
            .Include(s => s.Urun)
            .Include(s => s.Depo)
            .Where(s => s.Miktar > 0);

        if (parameters.DepoId.HasValue)
            query = query.Where(s => s.DepoId == parameters.DepoId);

        if (parameters.UrunId.HasValue)
            query = query.Where(s => s.UrunId == parameters.UrunId);

        if (parameters.SadeceDusukStok)
        {
            query = from stok in query
                    join minMax in _context.StokMinMax.AsNoTracking()
                    on new { stok.UrunId, stok.DepoId } equals new { minMax.UrunId, minMax.DepoId }
                    where stok.Miktar <= minMax.MinimumStok
                    select stok;
        }

        var stoklar = await query.OrderBy(s => s.Urun.Ad).ToListAsync();

        if (parameters.Format.ToUpper() == "EXCEL")
        {
            return GenerateStockExcel(stoklar, parameters);
        }
        else
        {
            return GenerateStockPdf(stoklar, parameters);
        }
    }

    public async Task<byte[]> GenerateFinancialReportAsync(FinancialReportDto parameters)
    {
        // Mali rapor verileri
        var cariHareketler = await _context.CariHareketler.AsNoTracking()
            .Include(h => h.Cari)
            .Where(h => h.Tarih >= parameters.FromDate && h.Tarih <= parameters.ToDate)
            .OrderBy(h => h.Tarih)
            .ToListAsync();

        var belgeler = await _context.Belgeler.AsNoTracking()
            .Where(b => b.Tarih >= parameters.FromDate && b.Tarih <= parameters.ToDate)
            .ToListAsync();

        if (parameters.Format.ToUpper() == "EXCEL")
        {
            return GenerateFinancialExcel(cariHareketler, belgeler, parameters);
        }
        else
        {
            return GenerateFinancialPdf(cariHareketler, belgeler, parameters);
        }
    }

    public async Task<byte[]> GenerateCariEkstreAsync(CariEkstreReportDto parameters)
    {
        var cari = await _context.Cariler.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == parameters.CariId);

        if (cari == null)
            throw new ArgumentException("Cari bulunamadı");

        var hareketler = await _context.CariHareketler.AsNoTracking()
            .Where(h => h.CariId == parameters.CariId &&
                       h.Tarih >= parameters.FromDate &&
                       h.Tarih <= parameters.ToDate)
            .OrderBy(h => h.Tarih)
            .ToListAsync();

        if (parameters.Format.ToUpper() == "EXCEL")
        {
            return GenerateCariEkstreExcel(cari, hareketler, parameters);
        }
        else
        {
            return GenerateCariEkstrePdf(cari, hareketler, parameters);
        }
    }

    public async Task<ReportExecution> QueueReportAsync(string reportType, string userId, object parameters)
    {
        var execution = new ReportExecution
        {
            ReportTemplateId = Guid.NewGuid(), // Temp
            ExecutedBy = userId,
            Parameters = JsonSerializer.Serialize(parameters),
            Status = "Queued"
        };

        _context.ReportExecutions.Add(execution);
        await _context.SaveChangesAsync();

        // Background job ile rapor üretilecek
        _ = Task.Run(async () => await ProcessReportAsync(execution.Id, reportType, parameters));

        return execution;
    }

    public async Task<List<ReportExecution>> GetUserReportsAsync(string userId, int count = 50)
    {
        return await _context.ReportExecutions.AsNoTracking()
            .Where(r => r.ExecutedBy == userId)
            .OrderByDescending(r => r.ExecutedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<byte[]?> DownloadReportAsync(Guid executionId, string userId)
    {
        var execution = await _context.ReportExecutions.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == executionId && r.ExecutedBy == userId && r.Status == "Completed");

        if (execution?.FilePath == null)
            return null;

        var fullPath = Path.Combine(_environment.ContentRootPath, execution.FilePath);

        if (File.Exists(fullPath))
        {
            return await File.ReadAllBytesAsync(fullPath);
        }

        return null;
    }

    private async Task ProcessReportAsync(Guid executionId, string reportType, object parameters)
    {
        try
        {
            var execution = await _context.ReportExecutions.FindAsync(executionId);
            if (execution == null) return;

            execution.Status = "Processing";
            await _context.SaveChangesAsync();

            byte[] reportData = null;
            string fileExtension = "";

            // Rapor tipine göre üretim
            switch (reportType.ToLower())
            {
                case "sales":
                    var salesParams = JsonSerializer.Deserialize<SalesReportDto>(execution.Parameters!);
                    reportData = await GenerateSalesReportAsync(salesParams!);
                    fileExtension = salesParams!.Format.ToLower() == "excel" ? ".xlsx" : ".pdf";
                    break;

                case "stock":
                    var stockParams = JsonSerializer.Deserialize<StockReportDto>(execution.Parameters!);
                    reportData = await GenerateStockReportAsync(stockParams!);
                    fileExtension = stockParams!.Format.ToLower() == "excel" ? ".xlsx" : ".pdf";
                    break;

                case "financial":
                    var financialParams = JsonSerializer.Deserialize<FinancialReportDto>(execution.Parameters!);
                    reportData = await GenerateFinancialReportAsync(financialParams!);
                    fileExtension = financialParams!.Format.ToLower() == "excel" ? ".xlsx" : ".pdf";
                    break;
            }

            if (reportData != null)
            {
                // Dosyayı kaydet
                var reportsDir = Path.Combine(_environment.ContentRootPath, "reports");
                Directory.CreateDirectory(reportsDir);

                var fileName = $"{reportType}_{executionId}{fileExtension}";
                var filePath = Path.Combine(reportsDir, fileName);

                await File.WriteAllBytesAsync(filePath, reportData);

                execution.Status = "Completed";
                execution.CompletedAt = DateTime.UtcNow;
                execution.FilePath = Path.Combine("reports", fileName);
                execution.FileName = fileName;
                execution.FileType = fileExtension.TrimStart('.');
                execution.FileSizeBytes = reportData.Length;
            }
            else
            {
                execution.Status = "Failed";
                execution.ErrorMessage = "Rapor üretilemedi";
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Rapor üretimi başarısız: {ExecutionId}", executionId);

            var execution = await _context.ReportExecutions.FindAsync(executionId);
            if (execution != null)
            {
                execution.Status = "Failed";
                execution.ErrorMessage = ex.Message;
                await _context.SaveChangesAsync();
            }
        }
    }

    private byte[] GenerateSalesExcel(List<Belge> belgeler, SalesReportDto parameters)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Satış Raporu");

        // Header
        worksheet.Cell(1, 1).Value = "Belge No";
        worksheet.Cell(1, 2).Value = "Tarih";
        worksheet.Cell(1, 3).Value = "Cari ID";
        worksheet.Cell(1, 4).Value = "Toplam Tutar";
        worksheet.Cell(1, 5).Value = "Açıklama";

        worksheet.Range(1, 1, 1, 5).Style.Font.Bold = true;
        worksheet.Range(1, 1, 1, 5).Style.Fill.BackgroundColor = XLColor.LightGray;

        // Data
        var row = 2;
        foreach (var belge in belgeler)
        {
            worksheet.Cell(row, 1).Value = belge.No;
            worksheet.Cell(row, 2).Value = belge.Tarih;
            worksheet.Cell(row, 3).Value = belge.CariId.ToString();
            worksheet.Cell(row, 4).Value = belge.ToplamTutar;
            worksheet.Cell(row, 5).Value = belge.Aciklama ?? "";
            row++;
        }

        // Format
        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private byte[] GenerateSalesPdf(List<Belge> belgeler, SalesReportDto parameters)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);

                page.Header()
                    .Text("Satış Raporu")
                    .SemiBold().FontSize(20).FontColor(Colors.Blue.Medium);

                page.Content()
                    .PaddingVertical(1, Unit.Centimetre)
                    .Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(3);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("Belge No").Bold();
                            header.Cell().Text("Tarih").Bold();
                            header.Cell().Text("Cari").Bold();
                            header.Cell().Text("Tutar").Bold();
                            header.Cell().Text("Açıklama").Bold();
                        });

                        foreach (var belge in belgeler)
                        {
                            table.Cell().Text(belge.No);
                            table.Cell().Text(belge.Tarih.ToString("dd.MM.yyyy"));
                            table.Cell().Text(belge.CariId.ToString());
                            table.Cell().Text($"{belge.ToplamTutar:C}");
                            table.Cell().Text(belge.Aciklama ?? "");
                        }
                    });

                page.Footer()
                    .AlignCenter()
                    .Text(x =>
                    {
                        x.Span("Sayfa ");
                        x.CurrentPageNumber();
                    });
            });
        }).GeneratePdf();
    }

    private byte[] GenerateStockExcel(List<StokOzet> stoklar, StockReportDto parameters)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Stok Raporu");

        // Header
        var headers = new[] { "Ürün Kodu", "Ürün Adı", "Depo", "Miktar", "Birim", "Ort. Maliyet", "Toplam Değer" };
        for (int i = 0; i < headers.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = headers[i];
        }

        worksheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        worksheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.LightBlue;

        // Data
        var row = 2;
        foreach (var stok in stoklar)
        {
            worksheet.Cell(row, 1).Value = stok.Urun.Kod;
            worksheet.Cell(row, 2).Value = stok.Urun.Ad;
            worksheet.Cell(row, 3).Value = stok.Depo.Ad;
            worksheet.Cell(row, 4).Value = stok.Miktar;
            worksheet.Cell(row, 5).Value = stok.Urun.Birim;
            worksheet.Cell(row, 6).Value = stok.OrtalamaMaliyet;
            worksheet.Cell(row, 7).Value = stok.Miktar * stok.OrtalamaMaliyet;
            row++;
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private byte[] GenerateStockPdf(List<StokOzet> stoklar, StockReportDto parameters)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1, Unit.Centimetre);

                page.Header()
                    .Text("Stok Raporu")
                    .SemiBold().FontSize(18).FontColor(Colors.Green.Medium);

                page.Content()
                    .PaddingVertical(0.5f, Unit.Centimetre)
                    .Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("Kod").Bold();
                            header.Cell().Text("Ürün Adı").Bold();
                            header.Cell().Text("Depo").Bold();
                            header.Cell().Text("Miktar").Bold();
                            header.Cell().Text("Birim").Bold();
                            header.Cell().Text("Ort. Maliyet").Bold();
                            header.Cell().Text("Toplam Değer").Bold();
                        });

                        foreach (var stok in stoklar)
                        {
                            table.Cell().Text(stok.Urun.Kod);
                            table.Cell().Text(stok.Urun.Ad);
                            table.Cell().Text(stok.Depo.Ad);
                            table.Cell().Text(stok.Miktar.ToString("N2"));
                            table.Cell().Text(stok.Urun.Birim);
                            table.Cell().Text(stok.OrtalamaMaliyet.ToString("C"));
                            table.Cell().Text((stok.Miktar * stok.OrtalamaMaliyet).ToString("C"));
                        }
                    });
            });
        }).GeneratePdf();
    }

    private byte[] GenerateFinancialExcel(List<CariHareket> hareketler, List<Belge> belgeler, FinancialReportDto parameters)
    {
        using var workbook = new XLWorkbook();

        // Cari Hareketler sayfası
        var hareketSheet = workbook.Worksheets.Add("Cari Hareketler");
        var headers1 = new[] { "Tarih", "Cari", "İşlem Türü", "Tutar", "Açıklama" };
        for (int i = 0; i < headers1.Length; i++)
        {
            hareketSheet.Cell(1, i + 1).Value = headers1[i];
        }

        var row = 2;
        foreach (var hareket in hareketler)
        {
            hareketSheet.Cell(row, 1).Value = hareket.Tarih;
            hareketSheet.Cell(row, 2).Value = hareket.Cari.Unvan;
            hareketSheet.Cell(row, 3).Value = hareket.IslemTuru;
            hareketSheet.Cell(row, 4).Value = hareket.Tutar;
            hareketSheet.Cell(row, 5).Value = hareket.Aciklama ?? "";
            row++;
        }

        hareketSheet.Columns().AdjustToContents();

        // Belgeler özeti sayfası
        var belgeSheet = workbook.Worksheets.Add("Belge Özeti");
        var summary = belgeler.GroupBy(b => new { b.BelgeTuru, b.Tarih.Date })
            .Select(g => new { g.Key.BelgeTuru, g.Key.Date, Count = g.Count(), Total = g.Sum(b => b.ToplamTutar) })
            .OrderBy(x => x.Date);

        belgeSheet.Cell(1, 1).Value = "Tarih";
        belgeSheet.Cell(1, 2).Value = "Belge Türü";
        belgeSheet.Cell(1, 3).Value = "Adet";
        belgeSheet.Cell(1, 4).Value = "Toplam Tutar";

        row = 2;
        foreach (var item in summary)
        {
            belgeSheet.Cell(row, 1).Value = item.Date;
            belgeSheet.Cell(row, 2).Value = item.BelgeTuru;
            belgeSheet.Cell(row, 3).Value = item.Count;
            belgeSheet.Cell(row, 4).Value = item.Total;
            row++;
        }

        belgeSheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private byte[] GenerateFinancialPdf(List<CariHareket> hareketler, List<Belge> belgeler, FinancialReportDto parameters)
    {
        // Mali rapor PDF implementasyonu
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);

                page.Header()
                    .Text("Mali Rapor")
                    .SemiBold().FontSize(20).FontColor(Colors.Red.Medium);

                page.Content().Column(column =>
                {
                    // Özet bilgiler
                    column.Item().Text($"Rapor Dönemi: {parameters.FromDate:dd.MM.yyyy} - {parameters.ToDate:dd.MM.yyyy}").FontSize(12);

                    var totalSales = belgeler.Where(b => b.BelgeTuru == "Satis").Sum(b => b.ToplamTutar);
                    var totalPurchases = belgeler.Where(b => b.BelgeTuru == "Alis").Sum(b => b.ToplamTutar);
                    var totalReceivables = hareketler.Where(h => h.IslemTuru == "Alacak").Sum(h => h.Tutar);
                    var totalPayables = hareketler.Where(h => h.IslemTuru == "Borç").Sum(h => h.Tutar);

                    column.Item().PaddingTop(20).Text("ÖZET BİLGİLER").Bold().FontSize(16);
                    column.Item().Text($"Toplam Satış: {totalSales:C}");
                    column.Item().Text($"Toplam Alış: {totalPurchases:C}");
                    column.Item().Text($"Toplam Alacak: {totalReceivables:C}");
                    column.Item().Text($"Toplam Borç: {totalPayables:C}");
                    column.Item().Text($"Net Durum: {(totalReceivables - totalPayables):C}").Bold();
                });
            });
        }).GeneratePdf();
    }

    private byte[] GenerateCariEkstreExcel(Cari cari, List<CariHareket> hareketler, CariEkstreReportDto parameters)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Cari Ekstre");

        // Cari bilgileri
        worksheet.Cell(1, 1).Value = "CARİ EKSTRESİ";
        worksheet.Cell(2, 1).Value = $"Cari: {cari.Unvan}";
        worksheet.Cell(3, 1).Value = $"Dönem: {parameters.FromDate:dd.MM.yyyy} - {parameters.ToDate:dd.MM.yyyy}";

        // Tablo başlıkları
        var row = 5;
        worksheet.Cell(row, 1).Value = "Tarih";
        worksheet.Cell(row, 2).Value = "İşlem Türü";
        worksheet.Cell(row, 3).Value = "Tutar";
        worksheet.Cell(row, 4).Value = "Bakiye";
        worksheet.Cell(row, 5).Value = "Açıklama";

        worksheet.Range(row, 1, row, 5).Style.Font.Bold = true;
        worksheet.Range(row, 1, row, 5).Style.Fill.BackgroundColor = XLColor.LightGray;

        // Hareketler
        decimal bakiye = 0;
        row++;

        foreach (var hareket in hareketler)
        {
            // Borç (+), Alacak (-) olarak bakiyeye yansıt
            var sign = hareket.IslemTuru.Equals("Borç", StringComparison.OrdinalIgnoreCase) ? 1 : -1;
            bakiye += sign * hareket.Tutar;

            worksheet.Cell(row, 1).Value = hareket.Tarih;
            worksheet.Cell(row, 2).Value = hareket.IslemTuru;
            worksheet.Cell(row, 3).Value = sign * hareket.Tutar; // Alacakları negatif göstermek için işaret uygula
            worksheet.Cell(row, 4).Value = bakiye;
            worksheet.Cell(row, 5).Value = hareket.Aciklama ?? "";
            row++;
        }

        // Toplamlar
        var toplamBorc = hareketler.Where(h => h.IslemTuru.Equals("Borç", StringComparison.OrdinalIgnoreCase)).Sum(h => h.Tutar);
        var toplamAlacak = hareketler.Where(h => h.IslemTuru.Equals("Alacak", StringComparison.OrdinalIgnoreCase)).Sum(h => h.Tutar);

        row += 1;
        worksheet.Cell(row, 2).Value = "Toplam Borç";
        worksheet.Cell(row, 3).Value = toplamBorc;
        worksheet.Range(row, 2, row, 3).Style.Font.Bold = true;

        row += 1;
        worksheet.Cell(row, 2).Value = "Toplam Alacak";
        worksheet.Cell(row, 3).Value = -toplamAlacak; // negatif gösterim
        worksheet.Range(row, 2, row, 3).Style.Font.Bold = true;

        row += 1;
        worksheet.Cell(row, 2).Value = "Net Bakiye";
        worksheet.Cell(row, 3).Value = bakiye;
        worksheet.Range(row, 2, row, 3).Style.Font.Bold = true;

        // Biçimlendirme
        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}

