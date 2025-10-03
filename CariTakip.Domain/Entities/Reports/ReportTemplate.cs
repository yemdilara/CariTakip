using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Reports { 
public class ReportTemplate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = default!;
    public string ReportType { get; set; } = default!; // "Sales", "Stock", "Financial"
    public string Template { get; set; } = default!; // JSON template
    public string? Description { get; set; }
    public string? Parameters { get; set; } // JSON parameters
    public bool IsSystem { get; set; } = false;
    public string CreatedBy { get; set; } = default!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
}
