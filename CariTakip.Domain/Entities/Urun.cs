using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities
{
    public class Urun
    {
        public Guid Id { get; set; }
        public string Kod { get; set; } = default!;
        public string Ad { get; set; } = default!;
        public string? Barkod { get; set; }
        public string Birim { get; set; } = "Adet";
        public bool Aktif { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

}
