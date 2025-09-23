using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities;

public class Cari
{
    public Guid Id { get; set; }
    public string Unvan { get; set; } = default!;
    public string? Telefon { get; set; }
    public string? Email { get; set; }
    public string? VergiNo { get; set; }
    public string? Adres { get; set; }

    public ICollection<CariHareket> Hareketler { get; set; } = new List<CariHareket>();
}
