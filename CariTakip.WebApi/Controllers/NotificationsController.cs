using CariTakip.Application.DTOs;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetNotifications([FromQuery] bool unreadOnly = false, [FromQuery] int count = 50)
    {
        var userId = User.Identity?.Name ?? "system";
        var notifications = await _notificationService.GetUserNotificationsAsync(userId, unreadOnly, count);
        return Ok(notifications);
    }

    [HttpPost("{notificationId:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid notificationId)
    {
        var userId = User.Identity?.Name ?? "system";
        await _notificationService.MarkAsReadAsync(userId, notificationId);
        return NoContent();
    }

    [HttpPost("mark-all-read")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = User.Identity?.Name ?? "system";
        await _notificationService.MarkAllAsReadAsync(userId);
        return NoContent();
    }

    [HttpDelete("{notificationId:guid}")]
    public async Task<IActionResult> DeleteNotification(Guid notificationId)
    {
        var userId = User.Identity?.Name ?? "system";
        await _notificationService.DeleteNotificationAsync(userId, notificationId);
        return NoContent();
    }

    [HttpPost("rules")]
    public async Task<IActionResult> CreateNotificationRule([FromBody] CreateNotificationRuleDto dto)
    {
        var userId = User.Identity?.Name ?? "system";
        dto.CreatedBy = userId;
        var rule = await _notificationService.CreateNotificationRuleAsync(dto);
        return Ok(rule);
    }

    [HttpGet("rules")]
    public async Task<IActionResult> GetNotificationRules()
    {
        var userId = User.Identity?.Name ?? "system";
        var rules = await _notificationService.GetNotificationRulesAsync(userId);
        return Ok(rules);
    }
}


