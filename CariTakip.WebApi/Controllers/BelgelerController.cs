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

        try
        {
            var cariExists = await _db.Cariler.AnyAsync(c => c.Id == dto.CariId);
            if (!cariExists)
                return BadRequest(new { title = "Hata", detail = "Seçilen cari bulunamadı." });

            foreach (var satir in dto.Satirlar)
            {
                var urunExists = await _db.Urunler.AnyAsync(u => u.Id == satir.UrunId);
                if (!urunExists)
                    return BadRequest(new { title = "Hata", detail = $"Ürün ID {satir.UrunId} bulunamadı." });

                var depoExists = await _db.Depolar.AnyAsync(d => d.Id == satir.DepoId);
                if (!depoExists)
                    return BadRequest(new { title = "Hata", detail = $"Depo ID {satir.DepoId} bulunamadı." });
            }

            var tur = (dto.BelgeTuru ?? "").Trim().ToLower(new CultureInfo("tr-TR"));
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
            await _db.SaveChangesAsync(); 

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
                    Tutar = tutar
                };

                _db.BelgeSatirlar.Add(bs);

                var ozet = await _db.StokOzetler
                    .FirstOrDefaultAsync(x => x.UrunId == s.UrunId && x.DepoId == s.DepoId);

                if (ozet == null)
                {
                    ozet = new StokOzet
                    {
                        Id = Guid.NewGuid(),
                        UrunId = s.UrunId,
                        DepoId = s.DepoId,
                        Miktar = 0,
                        OrtalamaMaliyet = 0
                    };
                    _db.StokOzetler.Add(ozet);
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
                    // Satış işlemi - stok düş
                    if (ozet.Miktar < s.Miktar)
                    {
                        await tx.RollbackAsync();
                        return BadRequest(new { title = "Yetersiz stok", detail = $"Ürün için yeterli stok yok. Mevcut: {ozet.Miktar}, İstenen: {s.Miktar}" });
                    }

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

            var satirlar = await _db.BelgeSatirlar.AsNoTracking()
                .Where(x => x.BelgeId == belge.Id)
                .Select(x => new BelgeSatirDto(x.Id, x.UrunId, x.DepoId, x.Miktar, x.BirimFiyat, x.Tutar))
                .ToListAsync();

            var resp = new BelgeDto(
                belge.Id, belge.No, belge.BelgeTuru, belge.CariId,
                belge.Tarih, belge.Aciklama, belge.ToplamTutar, satirlar
            );

            return CreatedAtAction(nameof(Getir), new { id = belge.Id }, resp);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return StatusCode(500, new { title = "Sistem Hatası", detail = ex.Message });
        }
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

    [HttpGet]
    public async Task<IActionResult> Liste(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? belgeTuru = null)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var q = _db.Belgeler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(belgeTuru))
        {
            q = q.Where(x => x.BelgeTuru.ToLower().Contains(belgeTuru.ToLower()));
        }

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(x => x.Tarih)
                           .Skip((page - 1) * pageSize)
                           .Take(pageSize)
                           .Select(x => new BelgeDto(
                               x.Id, x.No, x.BelgeTuru, x.CariId,
                               x.Tarih, x.Aciklama, x.ToplamTutar,
                               new List<BelgeSatirDto>()
                           ))
                           .ToListAsync();

        return Ok(new { items, page, pageSize, totalCount = total });
    }
}