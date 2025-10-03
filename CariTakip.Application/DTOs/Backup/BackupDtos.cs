using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Backup;

public class CreateBackupDto
{
    public string Name { get; set; } = default!;
    public bool IncludeAuditLogs { get; set; } = false;
    public bool Compress { get; set; } = true;
}

public class BackupInfoDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!;
    public DateTime CreatedAt { get; set; }
    public long SizeBytes { get; set; }
    public string Status { get; set; } = default!; // Creating, Completed, Failed
    public string? FilePath { get; set; }
    public bool IsCompressed { get; set; }
}

public class RestoreBackupDto
{
    public Guid BackupId { get; set; }
    public bool ConfirmDataLoss { get; set; }
}
