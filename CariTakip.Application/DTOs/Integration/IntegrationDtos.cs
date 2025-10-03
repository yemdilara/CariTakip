using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Integration;

public class EInvoiceDto
{
    public Guid Id { get; set; }
    public Guid BelgeId { get; set; }
    public string InvoiceNumber { get; set; } = default!;
    public string InvoiceType { get; set; } = default!;
    public string Status { get; set; } = default!;
    public DateTime CreatedAt { get; set; }
    public DateTime? SentDate { get; set; }
    public DateTime? ResponseDate { get; set; }
    public string? ResponseMessage { get; set; }
}

public class CreateEInvoiceDto
{
    public Guid BelgeId { get; set; }
    public string InvoiceType { get; set; } = "EInvoice"; // EInvoice, EArchive
}

public class CancelEInvoiceDto
{
    public string Reason { get; set; } = default!;
}

