using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities;
    public class Belge
    {
        public Guid Id { get; set; }
        public string No { get; set; } = default!;
        public string BelgeTuru { get; set; } = default!; 
        public Guid CariId { get; set; }
        public DateTime Tarih { get; set; } = DateTime.UtcNow;
        public string? Aciklama { get; set; }
        public decimal ToplamTutar { get; set; }

        public ICollection<BelgeSatir> Satirlar { get; set; } = new List<BelgeSatir>();
}


