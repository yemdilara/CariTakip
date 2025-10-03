using CariTakip.Application.DTOs;
using CariTakip.Application.DTOs.Reports;
using CariTakip.WebApi.Services.Reports;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpPost("sales")]
    public async Task<IActionResult> GenerateSalesReport([FromBody] SalesReportDto parameters)
    {
        var reportData = await _reportService.GenerateSalesReportAsync(parameters);
        var fileName = $"sales_report_{DateTime.Now:yyyyMMdd_HHmmss}.{parameters.Format.ToLower()}";
        var contentType = parameters.Format.ToLower() == "excel"
            ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            : "application/pdf";

        return File(reportData, contentType, fileName);
    }

    [HttpPost("stock")]
    public async Task<IActionResult> GenerateStockReport([FromBody] StockReportDto parameters)
    {
        var reportData = await _reportService.GenerateStockReportAsync(parameters);
        var fileName = $"stock_report_{DateTime.Now:yyyyMMdd_HHmmss}.{parameters.Format.ToLower()}";
        var contentType = parameters.Format.ToLower() == "excel"
            ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            : "application/pdf";

        return File(reportData, contentType, fileName);
    }

    [HttpPost("financial")]
    public async Task<IActionResult> GenerateFinancialReport([FromBody] FinancialReportDto parameters)
    {
        var reportData = await _reportService.GenerateFinancialReportAsync(parameters);
        var fileName = $"financial_report_{DateTime.Now:yyyyMMdd_HHmmss}.{parameters.Format.ToLower()}";
        var contentType = parameters.Format.ToLower() == "excel"
            ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            : "application/pdf";

        return File(reportData, contentType, fileName);
    }

    [HttpPost("queue")]
    public async Task<IActionResult> QueueReport([FromBody] QueueReportDto dto)
    {
        var userId = User.Identity?.Name ?? "system";
        var execution = await _reportService.QueueReportAsync(dto.ReportType, userId, dto.Parameters);
        return Ok(new { executionId = execution.Id, status = execution.Status });
    }

    [HttpGet("executions")]
    public async Task<IActionResult> GetReportExecutions([FromQuery] int count = 50)
    {
        var userId = User.Identity?.Name ?? "system";
        var executions = await _reportService.GetUserReportsAsync(userId, count);
        return Ok(executions);
    }

    [HttpGet("download/{executionId:guid}")]
    public async Task<IActionResult> DownloadReport(Guid executionId)
    {
        var userId = User.Identity?.Name ?? "system";
        var reportData = await _reportService.DownloadReportAsync(executionId, userId);

        if (reportData == null)
            return NotFound("Rapor bulunamadı veya hazır değil.");

        // Dosya tipini belirle
        var execution = (await _reportService.GetUserReportsAsync(userId, 1000))
            .FirstOrDefault(e => e.Id == executionId);

        if (execution == null)
            return NotFound();

        var contentType = execution.FileType?.ToLower() switch
        {
            "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "pdf" => "application/pdf",
            "csv" => "text/csv",
            _ => "application/octet-stream"
        };

        return File(reportData, contentType, execution.FileName ?? "report");
    }
}
