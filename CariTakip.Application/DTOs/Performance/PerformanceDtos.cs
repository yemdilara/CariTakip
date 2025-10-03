using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Performance;

public class PerformanceMetricsDto
{
    public double AverageResponseTime { get; set; }
    public double MaxResponseTime { get; set; }
    public long TotalRequests { get; set; }
    public long ErrorCount { get; set; }
    public double ErrorRate { get; set; }
    public double RequestsPerSecond { get; set; }
    public DateTime FromTime { get; set; }
    public DateTime ToTime { get; set; }
}

public class DatabasePerformanceDto
{
    public long ActiveConnections { get; set; }
    public long TotalQueries { get; set; }
    public double AverageQueryTime { get; set; }
    public double CacheHitRatio { get; set; }
    public long DatabaseSize { get; set; }
    public List<SlowQueryDto> SlowQueries { get; set; } = new();
}

public class SlowQueryDto
{
    public string Query { get; set; } = default!;
    public double ExecutionTime { get; set; }
    public int ExecutionCount { get; set; }
    public DateTime LastExecuted { get; set; }
}
