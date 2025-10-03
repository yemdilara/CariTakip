using CariTakip.Domain.Entities.Reports;

namespace CariTakip.WebApi.Services.Reports
{
    public interface IReportService
    {
        Task<byte[]> GenerateSalesReportAsync(SalesReportDto parameters);
        Task<byte[]> GenerateStockReportAsync(StockReportDto parameters);
        Task<byte[]> GenerateFinancialReportAsync(FinancialReportDto parameters);
        Task<byte[]> GenerateCariEkstreAsync(CariEkstreReportDto parameters);
        Task<ReportExecution> QueueReportAsync(string reportType, string userId, object parameters);
        Task<List<ReportExecution>> GetUserReportsAsync(string userId, int count = 50);
        Task<byte[]?> DownloadReportAsync(Guid executionId, string userId);
    }

}
