using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Security;

public class SecurityEventDto
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = default!; // Login, Logout, FailedLogin, DataAccess
    public string UserId { get; set; } = default!;
    public string IpAddress { get; set; } = default!;
    public string? UserAgent { get; set; }
    public DateTime Timestamp { get; set; }
    public string? Details { get; set; }
    public string Severity { get; set; } = default!; // Info, Warning, Critical
}

public class SecuritySummaryDto
{
    public int TotalLogins { get; set; }
    public int FailedLogins { get; set; }
    public int UniqueUsers { get; set; }
    public int SecurityAlerts { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public List<SecurityEventDto> RecentEvents { get; set; } = new();
}