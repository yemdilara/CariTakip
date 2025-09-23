using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs
{
  
    public record EkstreSatirDto(DateTime Tarih, string IslemTuru, decimal Tutar, string? Aciklama, decimal Bakiye);
    public record EkstreResponse(Guid CariId, string Unvan, DateTime? Baslangic, DateTime? Bitis, decimal ToplamBorc, decimal ToplamAlacak, decimal Bakiye, IReadOnlyList<EkstreSatirDto> Satirlar);
    public record BakiyeDto(Guid CariId, string Unvan, decimal Bakiye);

}
