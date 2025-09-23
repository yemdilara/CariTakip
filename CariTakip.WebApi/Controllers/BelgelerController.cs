using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using CariTakip.Infrastructure.Data;
using CariTakip.Domain.Entities;
using CariTakip.Application.DTOs;

namespace CariTakip.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BelgelerController : ControllerBase
{
    private readonly AppDbContext _db;
    public BelgelerController(AppDbContext db) => _db = db;

    
    private async Task<string> YeniBelgeNoAsync(string belgeTuru)
    {
        var prefix = belgeTuru.StartsWith("s", true, new CultureInfo("tr-TR")) ? "SAT" : "ALS";
        var today = DateTime.UtcNow.ToString("yyyyMMdd");
        var countToday = await _db.Belgeler.CountAsync(x => x.Tarih.Date == DateTime.UtcNow.Date);
        return $"{prefix}-{today}-{(countToday + 1).ToString().PadLeft(4, '0')}";
    }

    [HttpPost]
    public async Task<IActionResult> Ekle([FromBody] BelgeCreateDto dto)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();

        var tur = (dto.BelgeTuru ?? "").Trim().ToLower(new System.Globalization.CultureInfo("tr-TR"));
        var isSatis = tur.StartsWith("s");
        var isAlis = tur.StartsWith("a");

        var belge = new Belge
        {
            Id = Guid.NewGuid(),
            CariId = dto.CariId,
            BelgeTuru = isSatis ? "Satis" : "Alis",
            Tarih = dto.Tarih ?? DateTime.UtcNow,
            Aciklama = dto.Aciklama,
            No = await YeniBelgeNoAsync(isSatis ? "Satis" : "Alis")
        };

        _db.Belgeler.Add(belge); 

        decimal toplam = 0m;

        foreach (var s in dto.Satirlar)
        {
            var tutar = Math.Round(s.Miktar * s.BirimFiyat, 2);
            toplam += tutar;

            var bs = new BelgeSatir
            {
                Id = Guid.NewGuid(),
                BelgeId = belge.Id,
                UrunId = s.UrunId,
                DepoId = s.DepoId,
                Miktar = s.Miktar,
                BirimFiyat = s.BirimFiyat,
                Tutar = Math.Round(s.Miktar * s.BirimFiyat, 2)
            };

            belge.Satirlar.Add(bs); 

            
            var ozet = await _db.StokOzetler.SingleOrDefaultAsync(x => x.UrunId == s.UrunId && x.DepoId == s.DepoId);
            if (ozet is null)
            {
                ozet = new StokOzet { Id = Guid.NewGuid(), UrunId = s.UrunId, DepoId = s.DepoId, Miktar = 0, OrtalamaMaliyet = 0 };
                _db.StokOzetler.Add(ozet);
                await _db.SaveChangesAsync();
            }

            if (isAlis)
            {
                var toplamTutar = ozet.Miktar * ozet.OrtalamaMaliyet + s.Miktar * s.BirimFiyat;
                var yeniMiktar = ozet.Miktar + s.Miktar;
                var yeniMaliyet = yeniMiktar == 0 ? 0 : toplamTutar / yeniMiktar;

                ozet.Miktar = yeniMiktar;
                ozet.OrtalamaMaliyet = Math.Round(yeniMaliyet, 2);

                _db.StokHareketler.Add(new StokHareket
                {
                    Id = Guid.NewGuid(),
                    UrunId = s.UrunId,
                    DepoId = s.DepoId,
                    Tarih = belge.Tarih,
                    IslemTuru = "Giris",
                    Miktar = s.Miktar,
                    BirimFiyat = s.BirimFiyat,
                    Aciklama = $"Belge {belge.No} alış"
                });
            }
            else
            {
                if (ozet.Miktar < s.Miktar)
                    return BadRequest(new { title = "Yetersiz stok", detail = "Çıkış miktarı eldeki miktardan fazla." });

                ozet.Miktar -= s.Miktar;

                _db.StokHareketler.Add(new StokHareket
                {
                    Id = Guid.NewGuid(),
                    UrunId = s.UrunId,
                    DepoId = s.DepoId,
                    Tarih = belge.Tarih,
                    IslemTuru = "Cikis",
                    Miktar = s.Miktar,
                    BirimFiyat = null,
                    Aciklama = $"Belge {belge.No} satış"
                });
            }
        }

        belge.ToplamTutar = Math.Round(toplam, 2);

        _db.CariHareketler.Add(new CariHareket
        {
            Id = Guid.NewGuid(),
            CariId = belge.CariId,
            Tarih = belge.Tarih,
            Tutar = belge.ToplamTutar,
            IslemTuru = isSatis ? "Borç" : "Alacak",
            Aciklama = $"{belge.BelgeTuru} Belgesi {belge.No}"
        });

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        var resp = new BelgeDto(
            belge.Id, belge.No, belge.BelgeTuru, belge.CariId, belge.Tarih, belge.Aciklama, belge.ToplamTutar,
            await _db.BelgeSatirlar.AsNoTracking()
                .Where(x => x.BelgeId == belge.Id)
                .Select(x => new BelgeSatirDto(x.Id, x.UrunId, x.DepoId, x.Miktar, x.BirimFiyat, x.Tutar))
                .ToListAsync()
        );

        return CreatedAtAction(nameof(Getir), new { id = belge.Id }, resp);
    }


    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Getir(Guid id)
    {
        var b = await _db.Belgeler.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (b is null) return NotFound();

        var satirlar = await _db.BelgeSatirlar.AsNoTracking()
            .Where(x => x.BelgeId == id)
            .Select(x => new BelgeSatirDto(x.Id, x.UrunId, x.DepoId, x.Miktar, x.BirimFiyat, x.Tutar))
            .ToListAsync();

        var dto = new BelgeDto(b.Id, b.No, b.BelgeTuru, b.CariId, b.Tarih, b.Aciklama, b.ToplamTutar, satirlar);
        return Ok(dto);
    }
}
