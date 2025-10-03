using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Integration
{
    public class EInvoice
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid BelgeId { get; set; }
        public Belge Belge { get; set; } = default!;
        public string InvoiceNumber { get; set; } = default!;
        public string InvoiceType { get; set; } = default!; // EInvoice, EArchive
        public string Status { get; set; } = default!; // Draft, Sent, Accepted, Rejected, Cancelled
        public string? EInvoiceId { get; set; } // GIB'deki ID
        public string? UUID { get; set; } // Benzersiz kimlik
        public DateTime? SentDate { get; set; }
        public DateTime? ResponseDate { get; set; }
        public string? ResponseStatus { get; set; }
        public string? ResponseMessage { get; set; }
        public string? XmlContent { get; set; }
        public string? PdfPath { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = default!;
    }
}
