
    using CariTakip.Application.DTOs.Dashboard;
    using global::CariTakip.Domain.Entities.Dashboard;
    
    namespace CariTakip.WebApi.Services;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(string userId, DateTime? fromDate = null, DateTime? toDate = null);
    Task<List<SalesChartDto>> GetSalesChartDataAsync(string period = "monthly", int count = 12);
    Task<List<TopProductDto>> GetTopProductsAsync(int count = 10, string period = "monthly");
    Task<List<StockAlertDto>> GetStockAlertsAsync();
    Task<CashFlowDto> GetCashFlowAsync(DateTime? fromDate = null, DateTime? toDate = null);
    Task<List<DashboardWidget>> GetUserWidgetsAsync(string userId);
    Task<DashboardWidget> SaveWidgetAsync(string userId, CreateWidgetDto dto);
    Task DeleteWidgetAsync(string userId, Guid widgetId);
    Task UpdateWidgetPositionAsync(string userId, List<UpdateWidgetPositionDto> positions);
}