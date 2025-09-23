using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities;

public class CariHareket
{
    public Guid Id { get; set; }
    public Guid CariId { get; set; }
    [JsonIgnore]               // System.Text.Json.Serialization
    public Cari Cari { get; set; } = default!;

    public DateTime Tarih { get; set; } = DateTime.UtcNow;
    public decimal Tutar { get; set; }
    public string IslemTuru { get; set; } = default!; 
    public string? Aciklama { get; set; }
}
