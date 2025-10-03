using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace CariTakip.Application.DTOs.Reports;

public class SalesReportDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public Guid? CariId { get; set; }
    public string Format { get; set; } = "PDF"; // PDF, Excel
    public bool IncludeDetails { get; set; } = true;
}

public class StockReportDto
{
    public Guid? UrunId { get; set; }
    public Guid? DepoId { get; set; }
    public bool SadeceDusukStok { get; set; } = false;
    public string Format { get; set; } = "PDF";
}

public class FinancialReportDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string Format { get; set; } = "PDF";
    public bool IncludeCashFlow { get; set; } = true;
}

public class CariEkstreReportDto
{
    public Guid CariId { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string Format { get; set; } = "PDF";
}
public class QueueReportDto
{
    public string ReportType { get; set; } = default!;
    public object Parameters { get; set; } = default!;
}

