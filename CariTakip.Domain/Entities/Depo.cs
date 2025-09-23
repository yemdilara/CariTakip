using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities
{
    public class Depo
    {
        public Guid Id { get; set; }
        public string Kod { get; set; } = default!;
        public string Ad { get; set; } = default!;
    }

}
