using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs;

public record CariHareketDto(Guid Id, Guid CariId, DateTime Tarih, decimal Tutar, string IslemTuru, string? Aciklama);

public class CariHareketCreateDto
{
    public Guid CariId { get; set; }
    public decimal Tutar { get; set; }
    public string IslemTuru { get; set; } = default!; 
    public string? Aciklama { get; set; }
}

public class CariHareketUpdateDto
{
    public decimal Tutar { get; set; }
    public string IslemTuru { get; set; } = default!;
    public string? Aciklama { get; set; }
}
