using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Reports
{
    public class ReportExecution
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ReportTemplateId { get; set; }
        public ReportTemplate ReportTemplate { get; set; } = default!;
        public string ExecutedBy { get; set; } = default!;
        public DateTime ExecutedAt { get; set; } = DateTime.UtcNow;
        public string? Parameters { get; set; } // JSON
        public string Status { get; set; } = "Running"; // Running, Completed, Failed
        public string? FilePath { get; set; }
        public string? FileName { get; set; }
        public string? FileType { get; set; } // PDF, Excel, CSV
        public int? RecordCount { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? ErrorMessage { get; set; }
        public long? FileSizeBytes { get; set; }
    }
}
