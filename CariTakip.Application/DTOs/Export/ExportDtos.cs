using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Export;

public class ExportRequestDto
{
    public string EntityType { get; set; } = default!;
    public string Format { get; set; } = "Excel"; // Excel, CSV, JSON
    public List<string> Columns { get; set; } = new();
    public Dictionary<string, object> Filters { get; set; } = new();
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class ExportResultDto
{
    public string FileName { get; set; } = default!;
    public string ContentType { get; set; } = default!;
    public byte[] Data { get; set; } = default!;
    public int RecordCount { get; set; }
    public TimeSpan ProcessingTime { get; set; }
}
