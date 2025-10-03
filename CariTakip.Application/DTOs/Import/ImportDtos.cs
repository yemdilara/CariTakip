using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Import;

public class ImportRequestDto
{
    public string EntityType { get; set; } = default!; // Urun, Cari, Belge
    public string FileBase64 { get; set; } = default!;
    public string FileName { get; set; } = default!;
    public bool SkipFirstRow { get; set; } = true;
    public Dictionary<string, string> ColumnMapping { get; set; } = new(); // CSV column -> Entity property
}

public class ImportResultDto
{
    public bool Success { get; set; }
    public int TotalRows { get; set; }
    public int SuccessfulRows { get; set; }
    public int FailedRows { get; set; }
    public List<ImportErrorDto> Errors { get; set; } = new();
    public TimeSpan ProcessingTime { get; set; }
}

public class ImportErrorDto
{
    public int RowNumber { get; set; }
    public string Error { get; set; } = default!;
    public string? RowData { get; set; }
}
