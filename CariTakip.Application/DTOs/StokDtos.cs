using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs;

public record StokOzetDto(Guid UrunId, Guid DepoId, decimal Miktar, decimal OrtalamaMaliyet);

public class StokHareketCreateDto
{
    public Guid UrunId { get; set; }
    public Guid DepoId { get; set; }
    public string IslemTuru { get; set; } = default!; 
    public decimal Miktar { get; set; }               
    public decimal? BirimFiyat { get; set; }          
    public string? Aciklama { get; set; }
}
