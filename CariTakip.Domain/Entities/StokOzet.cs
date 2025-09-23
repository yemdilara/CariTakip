using CariTakip.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities {
    public class StokOzet
    {
        public Guid Id { get; set; }

        public Guid UrunId { get; set; }
        public Urun Urun { get; set; } = default!;

        public Guid DepoId { get; set; }
        public Depo Depo { get; set; } = default!;

        public decimal Miktar { get; set; }
        public decimal OrtalamaMaliyet { get; set; }
    }

}
