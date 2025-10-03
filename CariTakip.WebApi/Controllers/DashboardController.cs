using CariTakip.Application.DTOs.Dashboard;
using CariTakip.WebApi.Services;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
    {
        var userId = User.Identity?.Name ?? "system";
        var summary = await _dashboardService.GetDashboardSummaryAsync(userId, fromDate, toDate);
        return Ok(summary);
    }

    [HttpGet("sales-chart")]
    public async Task<IActionResult> GetSalesChart([FromQuery] string period = "monthly", [FromQuery] int count = 12)
    {
        var data = await _dashboardService.GetSalesChartDataAsync(period, count);
        return Ok(data);
    }

    [HttpGet("top-products")]
    public async Task<IActionResult> GetTopProducts([FromQuery] int count = 10, [FromQuery] string period = "monthly")
    {
        var products = await _dashboardService.GetTopProductsAsync(count, period);
        return Ok(products);
    }

    [HttpGet("stock-alerts")]
    public async Task<IActionResult> GetStockAlerts()
    {
        var alerts = await _dashboardService.GetStockAlertsAsync();
        return Ok(alerts);
    }

    [HttpGet("cash-flow")]
    public async Task<IActionResult> GetCashFlow([FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
    {
        var cashFlow = await _dashboardService.GetCashFlowAsync(fromDate, toDate);
        return Ok(cashFlow);
    }

    [HttpGet("widgets")]
    public async Task<IActionResult> GetUserWidgets()
    {
        var userId = User.Identity?.Name ?? "system";
        var widgets = await _dashboardService.GetUserWidgetsAsync(userId);
        return Ok(widgets);
    }

    [HttpPost("widgets")]
    public async Task<IActionResult> SaveWidget([FromBody] CreateWidgetDto dto)
    {
        var userId = User.Identity?.Name ?? "system";
        var widget = await _dashboardService.SaveWidgetAsync(userId, dto);
        return CreatedAtAction(nameof(GetUserWidgets), widget);
    }

    [HttpDelete("widgets/{widgetId:guid}")]
    public async Task<IActionResult> DeleteWidget(Guid widgetId)
    {
        var userId = User.Identity?.Name ?? "system";
        await _dashboardService.DeleteWidgetAsync(userId, widgetId);
        return NoContent();
    }
}