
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
    private readonly ILogger<BelgelerController> _logger;

    public BelgelerController(AppDbContext db, ILogger<BelgelerController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Ekle([FromBody] BelgeCreateDto dto)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            _logger.LogInformation("Belge oluşturma başlıyor: {BelgeTuru}", dto.BelgeTuru);

            // Input validation
            if (dto.Satirlar == null || !dto.Satirlar.Any())
            {
                return BadRequest(new { message = "En az bir satır olmalı." });
            }

            var tur = (dto.BelgeTuru ?? "").Trim().ToLower(new CultureInfo("tr-TR"));
            var isSatis = tur.StartsWith("s");
            var isAlis = tur.StartsWith("a");

            if (!isSatis && !isAlis)
            {
                return BadRequest(new { message = "Belge türü 'Satis' veya 'Alis' olmalı." });
            }

            // Cari var mı kontrol et
            var cariExists = await _db.Cariler.AsNoTracking()
                .AnyAsync(c => c.Id == dto.CariId);

            if (!cariExists)
            {
                _logger.LogWarning("Cari bulunamadı: {CariId}", dto.CariId);
                return BadRequest(new { message = "Cari bulunamadı." });
            }

            // Ürün ve depo kontrolü
            var urunIds = dto.Satirlar.Select(s => s.UrunId).Distinct().ToList();
            var depoIds = dto.Satirlar.Select(s => s.DepoId).Distinct().ToList();

            var mevcutUrunler = await _db.Urunler.AsNoTracking()
                .Where(u => urunIds.Contains(u.Id))
                .Select(u => u.Id)
                .ToListAsync();

            var mevcutDepolar = await _db.Depolar.AsNoTracking()
                .Where(d => depoIds.Contains(d.Id))
                .Select(d => d.Id)
                .ToListAsync();

            var eksikUrunler = urunIds.Except(mevcutUrunler).ToList();
            var eksikDepolar = depoIds.Except(mevcutDepolar).ToList();

            if (eksikUrunler.Any())
            {
                _logger.LogWarning("Eksik ürünler: {UrunIds}", string.Join(", ", eksikUrunler));
                return BadRequest(new { message = $"Bu ürün ID'leri bulunamadı: {string.Join(", ", eksikUrunler)}" });
            }

            if (eksikDepolar.Any())
            {
                _logger.LogWarning("Eksik depolar: {DepoIds}", string.Join(", ", eksikDepolar));
                return BadRequest(new { message = $"Bu depo ID'leri bulunamadı: {string.Join(", ", eksikDepolar)}" });
            }

            // Belge oluştur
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
            _logger.LogInformation("Belge oluşturuldu: {BelgeNo}", belge.No);

            decimal toplam = 0m;

            // Satış için stok kontrol et
            if (isSatis)
            {
                foreach (var satir in dto.Satirlar)
                {
                    var mevcutStok = await _db.StokOzetler.AsNoTracking()
                        .Where(s => s.UrunId == satir.UrunId && s.DepoId == satir.DepoId)
                        .Select(s => s.Miktar)
                        .FirstOrDefaultAsync();

                    if (mevcutStok < satir.Miktar)
                    {
                        var urun = await _db.Urunler.AsNoTracking()
                            .Where(u => u.Id == satir.UrunId)
                            .Select(u => new { u.Kod, u.Ad })
                            .FirstAsync();

                        var depo = await _db.Depolar.AsNoTracking()
                            .Where(d => d.Id == satir.DepoId)
                            .Select(d => new { d.Kod, d.Ad })
                            .FirstAsync();

                        await transaction.RollbackAsync();
                        return BadRequest(new
                        {
                            message = $"Yetersiz stok: {urun.Kod} - {urun.Ad} ({depo.Kod}). Mevcut: {mevcutStok}, İstenen: {satir.Miktar}"
                        });
                    }
                }
            }

            // Belge satırları oluştur
            foreach (var s in dto.Satirlar)
            {
                var tutar = Math.Round(s.Miktar * s.BirimFiyat, 4);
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
                _logger.LogDebug("Belge satırı eklendi: {UrunId} - {DepoId} - {Miktar}",
                    s.UrunId, s.DepoId, s.Miktar);

                // Stok hareketleri ve özet güncelleme
                await StokIslemleriniYap(s, belge, isAlis);
            }

            belge.ToplamTutar = Math.Round(toplam, 4);

            // Cari hareket ekle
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
            await transaction.CommitAsync();

            _logger.LogInformation("Belge başarıyla oluşturuldu: {BelgeNo} - {ToplamTutar:C}",
                belge.No, belge.ToplamTutar);

            // Response oluştur
            var satirlarResponse = await _db.BelgeSatirlar.AsNoTracking()
                .Where(x => x.BelgeId == belge.Id)
                .Select(x => new BelgeSatirDto(x.Id, x.UrunId, x.DepoId, x.Miktar, x.BirimFiyat, x.Tutar))
                .ToListAsync();

            var response = new BelgeDto(
                belge.Id, belge.No, belge.BelgeTuru, belge.CariId,
                belge.Tarih, belge.Aciklama, belge.ToplamTutar, satirlarResponse);

            return CreatedAtAction(nameof(Getir), new { id = belge.Id }, response);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Belge oluşturulurken hata: {@Dto}", dto);
            return StatusCode(500, new { message = "Belge oluşturulurken hata oluştu.", error = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Getir(Guid id)
    {
        try
        {
            var belge = await _db.Belgeler.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (belge == null)
            {
                return NotFound(new { message = "Belge bulunamadı." });
            }

            var satirlar = await _db.BelgeSatirlar.AsNoTracking()
                .Where(x => x.BelgeId == id)
                .Select(x => new BelgeSatirDto(x.Id, x.UrunId, x.DepoId, x.Miktar, x.BirimFiyat, x.Tutar))
                .ToListAsync();

            var response = new BelgeDto(belge.Id, belge.No, belge.BelgeTuru, belge.CariId,
                belge.Tarih, belge.Aciklama, belge.ToplamTutar, satirlar);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Belge getirilirken hata: {BelgeId}", id);
            return StatusCode(500, new { message = "Belge getirilirken hata oluştu." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Liste(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? belgeTuru = null,
        [FromQuery] Guid? cariId = null,
        [FromQuery] DateTime? baslangicTarih = null,
        [FromQuery] DateTime? bitisTarih = null)
    {
        try
        {
            page = Math.Max(1, page);
            pageSize = Math.Min(Math.Max(1, pageSize), 100);

            var query = _db.Belgeler.AsNoTracking();

            if (!string.IsNullOrEmpty(belgeTuru))
            {
                query = query.Where(x => x.BelgeTuru.ToLower().Contains(belgeTuru.ToLower()));
            }

            if (cariId.HasValue)
            {
                query = query.Where(x => x.CariId == cariId.Value);
            }

            if (baslangicTarih.HasValue)
            {
                query = query.Where(x => x.Tarih >= baslangicTarih.Value);
            }

            if (bitisTarih.HasValue)
            {
                query = query.Where(x => x.Tarih <= bitisTarih.Value);
            }

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.Tarih)
                .ThenByDescending(x => x.No)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    x.Id,
                    x.No,
                    x.BelgeTuru,
                    x.CariId,
                    x.Tarih,
                    x.Aciklama,
                    x.ToplamTutar
                })
                .ToListAsync();

            return Ok(new
            {
                items,
                pagination = new
                {
                    page,
                    pageSize,
                    totalCount,
                    totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Belge listesi getirilirken hata");
            return StatusCode(500, new { message = "Belge listesi getirilirken hata oluştu." });
        }
    }

    private async Task<string> YeniBelgeNoAsync(string belgeTuru)
    {
        var prefix = belgeTuru.StartsWith("S", StringComparison.OrdinalIgnoreCase) ? "SAT" : "ALS";
        var today = DateTime.UtcNow.ToString("yyyyMMdd");

        var countToday = await _db.Belgeler.AsNoTracking()
            .CountAsync(x => x.Tarih.Date == DateTime.UtcNow.Date && x.BelgeTuru == belgeTuru);

        return $"{prefix}-{today}-{(countToday + 1).ToString().PadLeft(4, '0')}";
    }
    private async Task StokIslemleriniYap(BelgeSatirCreateDto satir, Belge belge, bool isAlis)
    {
        var ozet = await _db.StokOzetler
            .FirstOrDefaultAsync(x => x.UrunId == satir.UrunId && x.DepoId == satir.DepoId);

        if (ozet == null)
        {
            ozet = new StokOzet
            {
                Id = Guid.NewGuid(),
                UrunId = satir.UrunId,
                DepoId = satir.DepoId,
                Miktar = 0,
                OrtalamaMaliyet = 0
            };
            _db.StokOzetler.Add(ozet);
        }

        if (isAlis)
        {
            // Ortalama maliyetli alış işlemi
            var toplamTutar = ozet.Miktar * ozet.OrtalamaMaliyet + satir.Miktar * satir.BirimFiyat;
            var yeniMiktar = ozet.Miktar + satir.Miktar;
            var yeniMaliyet = yeniMiktar == 0 ? 0 : toplamTutar / yeniMiktar;

            ozet.Miktar = yeniMiktar;
            ozet.OrtalamaMaliyet = Math.Round(yeniMaliyet, 4);

            _db.StokHareketler.Add(new StokHareket
            {
                Id = Guid.NewGuid(),
                UrunId = satir.UrunId,
                DepoId = satir.DepoId,
                Tarih = belge.Tarih,
                IslemTuru = "Giris",
                Miktar = satir.Miktar,
                BirimFiyat = satir.BirimFiyat,
                Aciklama = $"Belge {belge.No} alış"
            });
        }
        else
        {
            // Satış işlemi - stok çıkışı
            ozet.Miktar -= satir.Miktar;

            _db.StokHareketler.Add(new StokHareket
            {
                Id = Guid.NewGuid(),
                UrunId = satir.UrunId,
                DepoId = satir.DepoId,
                Tarih = belge.Tarih,
                IslemTuru = "Cikis",
                Miktar = satir.Miktar,
                BirimFiyat = null, // Satışta maliyet yok
                Aciklama = $"Belge {belge.No} satış"
            });
        }
    }
}

