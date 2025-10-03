using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Health;

public class SystemHealthDto
{
    public string Status { get; set; } = default!; // Healthy, Degraded, Unhealthy
    public List<ComponentHealthDto> Components { get; set; } = new();
    public DateTime CheckedAt { get; set; } = DateTime.UtcNow;
    public TimeSpan ResponseTime { get; set; }
}

public class ComponentHealthDto
{
    public string Name { get; set; } = default!;
    public string Status { get; set; } = default!;
    public string? Description { get; set; }
    public TimeSpan ResponseTime { get; set; }
    public Dictionary<string, object> Data { get; set; } = new();
}
