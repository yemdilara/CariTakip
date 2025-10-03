using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using CariTakip.Infrastructure.Data;
using CariTakip.Domain.Entities;
using CariTakip.Application.DTOs;
using CariTakip.WebApi.Services;

namespace CariTakip.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("CriticalOperations")]
public class SecureBelgelerController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICacheService _cache;
    private readonly ISecurityService _security;
    private readonly ILogger<SecureBelgelerController> _logger;

    public SecureBelgelerController(
        AppDbContext db,
        ICacheService cache,
        ISecurityService security,
        ILogger<SecureBelgelerController> logger)
    {
        _db = db;
        _cache = cache;
        _security = security;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Ekle([FromBody] BelgeCreateDto dto)
    {
        // Input validation
        if (!_security.IsValidInput(dto.BelgeTuru))
        {
            return BadRequest(new { message = "Belge türü geçersiz karakterler içeriyor." });
        }

        if (!_security.IsValidGuid(dto.CariId.ToString()))
        {
            return BadRequest(new { message = "Geçersiz cari ID formatı." });
        }

        if (dto.Satirlar == null || !dto.Satirlar.Any() || dto.Satirlar.Count > 100)
        {
            return BadRequest(new { message = "En az 1, en fazla 100 satır olabilir." });
        }

        // Validate all line items
        foreach (var satir in dto.Satirlar)
        {
            if (!_security.IsValidGuid(satir.UrunId.ToString()) ||
                !_security.IsValidGuid(satir.DepoId.ToString()))
            {
                return BadRequest(new { message = "Satırlarda geçersiz ID formatları." });
            }

            if (satir.Miktar <= 0 || satir.BirimFiyat <= 0)
            {
                return BadRequest(new { message = "Miktar ve birim fiyat 0'dan büyük olmalı." });
            }
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            var tur = _security.SanitizeInput(dto.BelgeTuru).Trim().ToLower(new CultureInfo("tr-TR"));
            var isSatis = tur.StartsWith("s");
            var isAlis = tur.StartsWith("a");

            if (!isSatis && !isAlis)
            {
                return BadRequest(new { message = "Belge türü 'Satis' veya 'Alis' olmalı." });
            }

            // Cari kontrolü
            var cariExists = await _db.Cariler.AsNoTracking()
                .AnyAsync(c => c.Id == dto.CariId);

            if (!cariExists)
            {
                return BadRequest(new { message = "Cari bulunamadı." });
            }

            // Ürün ve depo kontrolleri
            var urunIds = dto.Satirlar.Select(s => s.UrunId).Distinct().ToList();
            var depoIds = dto.Satirlar.Select(s => s.DepoId).Distinct().ToList();

            var existingUrunCount = await _db.Urunler.AsNoTracking()
                .CountAsync(u => urunIds.Contains(u.Id));
            var existingDepoCount = await _db.Depolar.AsNoTracking()
                .CountAsync(d => depoIds.Contains(d.Id));

            if (existingUrunCount != urunIds.Count)
            {
                return BadRequest(new { message = "Bazı ürünler bulunamadı." });
            }

            if (existingDepoCount != depoIds.Count)
            {
                return BadRequest(new { message = "Bazı depolar bulunamadı." });
            }

            // Satış için stok kontrolü
            if (isSatis)
            {
                var stokKontrolu = await StokKontrolEt(dto.Satirlar);
                if (!stokKontrolu.Success)
                {
                    return BadRequest(new { message = stokKontrolu.Message });
                }
            }

            var belge = new Belge
            {
                Id = Guid.NewGuid(),
                CariId = dto.CariId,
                BelgeTuru = isSatis ? "Satis" : "Alis",
                Tarih = dto.Tarih ?? DateTime.UtcNow,
                Aciklama = string.IsNullOrWhiteSpace(dto.Aciklama) ? null : _security.SanitizeInput(dto.Aciklama),
                No = await YeniBelgeNoAsync(isSatis ? "Satis" : "Alis")
            };

            _db.Belgeler.Add(belge);

            decimal toplam = 0m;
            var stokGuncellemeListesi = new List<(Guid UrunId, Guid DepoId, decimal Miktar, decimal BirimFiyat, bool IsGiris)>();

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

                belge.Satirlar.Add(bs);
                stokGuncellemeListesi.Add((s.UrunId, s.DepoId, s.Miktar, s.BirimFiyat, isAlis));
            }

            belge.ToplamTutar = Math.Round(toplam, 4);

            // Stok güncellemeleri
            await StokGuncellemeleriniUygula(stokGuncellemeListesi, belge);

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

            // Cache invalidation
            await _cache.RemoveByPatternAsync("belge_");
            await _cache.RemoveByPatternAsync("stok_");
            await _cache.RemoveAsync($"bakiye_{dto.CariId}");

            var resp = new BelgeDto(
                belge.Id, belge.No, belge.BelgeTuru, belge.CariId, belge.Tarih, belge.Aciklama, belge.ToplamTutar,
                await _db.BelgeSatirlar.AsNoTracking()
                    .Where(x => x.BelgeId == belge.Id)
                    .Select(x => new BelgeSatirDto(x.Id, x.UrunId, x.DepoId, x.Miktar, x.BirimFiyat, x.Tutar))
                    .ToListAsync()
            );

            _logger.LogInformation("Yeni belge oluşturuldu: {BelgeNo} - {BelgeTuru} - {ToplamTutar:C}",
                belge.No, belge.BelgeTuru, belge.ToplamTutar);

            return CreatedAtAction(nameof(Getir), new { id = belge.Id }, resp);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Belge oluşturulurken hata: {@Dto}", dto);
            return StatusCode(500, new { message = "Belge oluşturulurken hata oluştu." });
        }
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Getir(Guid id)
    {
        if (!_security.IsValidGuid(id.ToString()))
        {
            return BadRequest(new { message = "Geçersiz ID formatı." });
        }

        var cacheKey = $"belge_{id}";
        var cached = await _cache.GetAsync<BelgeDto>(cacheKey);

        if (cached != null)
        {
            return Ok(cached);
        }

        var belge = await _db.Belgeler.AsNoTracking()
            .Include(b => b.Satirlar)
            .ThenInclude(s => s.Urun)
            .Include(b => b.Satirlar)
            .ThenInclude(s => s.Depo)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (belge == null) return NotFound();

        var satirlar = belge.Satirlar.Select(x => new BelgeSatirDto(
            x.Id, x.UrunId, x.DepoId, x.Miktar, x.BirimFiyat, x.Tutar
        )).ToList();

        var dto = new BelgeDto(belge.Id, belge.No, belge.BelgeTuru, belge.CariId,
            belge.Tarih, belge.Aciklama, belge.ToplamTutar, satirlar);

        await _cache.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(30));
        return Ok(dto);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Liste(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? belgeTuru = null,
        [FromQuery] Guid? cariId = null,
        [FromQuery] DateTime? baslangicTarih = null,
        [FromQuery] DateTime? bitisTarih = null,
        [FromQuery] string? belgeNo = null)
    {
        // Input validation
        page = Math.Max(1, page);
        pageSize = Math.Min(Math.Max(1, pageSize), 100);

        if (cariId.HasValue && !_security.IsValidGuid(cariId.ToString()!))
        {
            return BadRequest(new { message = "Geçersiz cari ID formatı." });
        }

        if (!string.IsNullOrEmpty(belgeTuru) && !_security.IsValidInput(belgeTuru))
        {
            return BadRequest(new { message = "Belge türü geçersiz karakterler içeriyor." });
        }

        if (!string.IsNullOrEmpty(belgeNo) && !_security.IsValidInput(belgeNo))
        {
            return BadRequest(new { message = "Belge no geçersiz karakterler içeriyor." });
        }

        var cacheKey = $"belgeler_page_{page}_size_{pageSize}_tur_{belgeTuru ?? "null"}_cari_{cariId?.ToString() ?? "null"}_baslangic_{baslangicTarih?.ToString("yyyyMMdd") ?? "null"}_bitis_{bitisTarih?.ToString("yyyyMMdd") ?? "null"}_no_{belgeNo ?? "null"}";
        var cached = await _cache.GetAsync<object>(cacheKey);

        if (cached != null)
        {
            return Ok(cached);
        }

        var query = _db.Belgeler.AsNoTracking();

        if (!string.IsNullOrEmpty(belgeTuru))
        {
            var sanitizedTur = _security.SanitizeInput(belgeTuru);
            query = query.Where(x => x.BelgeTuru.ToLower().Contains(sanitizedTur.ToLower()));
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

        if (!string.IsNullOrEmpty(belgeNo))
        {
            var sanitizedNo = _security.SanitizeInput(belgeNo);
            query = query.Where(x => x.No.ToLower().Contains(sanitizedNo.ToLower()));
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
                x.ToplamTutar,
                SatirSayisi = x.Satirlar.Count()
            })
            .ToListAsync();

        var result = new
        {
            items,
            pagination = new
            {
                page,
                pageSize,
                totalCount,
                totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            }
        };

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(10));
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> BelgeIptal(Guid id, [FromBody] string? iptalNedeni = null)
    {
        if (!_security.IsValidGuid(id.ToString()))
        {
            return BadRequest(new { message = "Geçersiz ID formatı." });
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            var belge = await _db.Belgeler
                .Include(b => b.Satirlar)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (belge == null)
            {
                return NotFound();
            }

            // İptal için reverse işlemler
            var isSatis = belge.BelgeTuru == "Satis";

            // Stok güncellemelerini geri al
            foreach (var satir in belge.Satirlar)
            {
                var ozet = await _db.StokOzetler
                    .SingleOrDefaultAsync(x => x.UrunId == satir.UrunId && x.DepoId == satir.DepoId);

                if (ozet != null)
                {
                    if (isSatis)
                    {
                        // Satış iptalinde stok geri verilir
                        ozet.Miktar += satir.Miktar;
                    }
                    else
                    {
                        // Alış iptalinde stok azaltılır
                        if (ozet.Miktar < satir.Miktar)
                        {
                            return BadRequest(new
                            {
                                message = $"İptal edilemez. {satir.UrunId} ürününün stoku yetersiz."
                            });
                        }

                        ozet.Miktar -= satir.Miktar;

                        // Ortalama maliyeti yeniden hesapla (basit versiyon)
                        if (ozet.Miktar == 0)
                        {
                            ozet.OrtalamaMaliyet = 0;
                        }
                    }
                }

                // İptal stok hareketi ekle
                _db.StokHareketler.Add(new StokHareket
                {
                    Id = Guid.NewGuid(),
                    UrunId = satir.UrunId,
                    DepoId = satir.DepoId,
                    Tarih = DateTime.UtcNow,
                    IslemTuru = isSatis ? "Giris" : "Cikis",
                    Miktar = satir.Miktar,
                    BirimFiyat = isSatis ? null : satir.BirimFiyat,
                    Aciklama = $"Belge {belge.No} iptali - {iptalNedeni ?? "Belirtilmemiş"}"
                });
            }

            // Cari hareket iptali
            _db.CariHareketler.Add(new CariHareket
            {
                Id = Guid.NewGuid(),
                CariId = belge.CariId,
                Tarih = DateTime.UtcNow,
                Tutar = belge.ToplamTutar,
                IslemTuru = isSatis ? "Alacak" : "Borç", // Reverse
                Aciklama = $"{belge.BelgeTuru} Belgesi {belge.No} İptali - {iptalNedeni ?? "Belirtilmemiş"}"
            });

            // Belgeyi sil (soft delete yerine hard delete)
            _db.Belgeler.Remove(belge);

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            // Cache invalidation
            await _cache.RemoveByPatternAsync("belge_");
            await _cache.RemoveByPatternAsync("stok_");
            await _cache.RemoveAsync($"bakiye_{belge.CariId}");

            _logger.LogWarning("Belge iptal edildi: {BelgeNo} - {BelgeTuru} - Neden: {Neden}",
                belge.No, belge.BelgeTuru, iptalNedeni ?? "Belirtilmemiş");

            return Ok(new { message = $"Belge {belge.No} başarıyla iptal edildi." });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Belge iptal edilirken hata: {BelgeId}", id);
            return StatusCode(500, new { message = "Belge iptal edilirken hata oluştu." });
        }
    }

    [HttpGet("ozet")]
    [AllowAnonymous]
    public async Task<IActionResult> BelgeOzeti(
        [FromQuery] DateTime? baslangicTarih = null,
        [FromQuery] DateTime? bitisTarih = null)
    {
        var cacheKey = $"belge_ozet_{baslangicTarih?.ToString("yyyyMMdd") ?? "null"}_{bitisTarih?.ToString("yyyyMMdd") ?? "null"}";
        var cached = await _cache.GetAsync<object>(cacheKey);

        if (cached != null)
        {
            return Ok(cached);
        }

        var query = _db.Belgeler.AsNoTracking();

        if (baslangicTarih.HasValue)
            query = query.Where(x => x.Tarih >= baslangicTarih.Value);

        if (bitisTarih.HasValue)
            query = query.Where(x => x.Tarih <= bitisTarih.Value);

        var ozet = await query
            .GroupBy(x => x.BelgeTuru)
            .Select(g => new
            {
                BelgeTuru = g.Key,
                BelgeSayisi = g.Count(),
                ToplamTutar = g.Sum(x => x.ToplamTutar),
                OrtalamaTutar = g.Average(x => x.ToplamTutar)
            })
            .ToListAsync();

        var gunlukOzet = await query
            .GroupBy(x => x.Tarih.Date)
            .Select(g => new
            {
                Tarih = g.Key,
                BelgeSayisi = g.Count(),
                ToplamTutar = g.Sum(x => x.ToplamTutar)
            })
            .OrderByDescending(x => x.Tarih)
            .Take(30) // Son 30 gün
            .ToListAsync();

        var result = new
        {
            belgeTuruOzeti = ozet,
            gunlukOzet,
            genelToplam = ozet.Sum(x => x.ToplamTutar),
            toplamBelgeSayisi = ozet.Sum(x => x.BelgeSayisi)
        };

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(30));
        return Ok(result);
    }

    private async Task<string> YeniBelgeNoAsync(string belgeTuru)
    {
        var prefix = belgeTuru.StartsWith("S", StringComparison.OrdinalIgnoreCase) ? "SAT" : "ALS";
        var today = DateTime.UtcNow.ToString("yyyyMMdd");

        var countToday = await _db.Belgeler.AsNoTracking()
            .CountAsync(x => x.Tarih.Date == DateTime.UtcNow.Date && x.BelgeTuru == belgeTuru);

        return $"{prefix}-{today}-{(countToday + 1).ToString().PadLeft(4, '0')}";
    }

    private async Task<(bool Success, string Message)> StokKontrolEt(List<BelgeSatirCreateDto> satirlar)
    {
        foreach (var satir in satirlar)
        {
            var ozet = await _db.StokOzetler.AsNoTracking()
                .FirstOrDefaultAsync(x => x.UrunId == satir.UrunId && x.DepoId == satir.DepoId);

            if (ozet == null || ozet.Miktar < satir.Miktar)
            {
                var urun = await _db.Urunler.AsNoTracking()
                    .Where(x => x.Id == satir.UrunId)
                    .Select(x => new { x.Kod, x.Ad })
                    .FirstOrDefaultAsync();

                var depo = await _db.Depolar.AsNoTracking()
                    .Where(x => x.Id == satir.DepoId)
                    .Select(x => new { x.Kod, x.Ad })
                    .FirstOrDefaultAsync();

                return (false, $"Yetersiz stok: {urun?.Kod} - {urun?.Ad} ({depo?.Kod}). Mevcut: {ozet?.Miktar ?? 0}, İstenen: {satir.Miktar}");
            }
        }

        return (true, "");
    }

    private async Task StokGuncellemeleriniUygula(
        List<(Guid UrunId, Guid DepoId, decimal Miktar, decimal BirimFiyat, bool IsGiris)> guncellemeler,
        Belge belge)
    {
        foreach (var (UrunId, DepoId, Miktar, BirimFiyat, IsGiris) in guncellemeler)
        {
            var ozet = await _db.StokOzetler
                .SingleOrDefaultAsync(x => x.UrunId == UrunId && x.DepoId == DepoId);

            if (ozet == null)
            {
                ozet = new StokOzet
                {
                    Id = Guid.NewGuid(),
                    UrunId = UrunId,
                    DepoId = DepoId,
                    Miktar = 0,
                    OrtalamaMaliyet = 0
                };
                _db.StokOzetler.Add(ozet);
            }

            if (IsGiris) // Alış
            {
                var toplamTutar = ozet.Miktar * ozet.OrtalamaMaliyet + Miktar * BirimFiyat;
                var yeniMiktar = ozet.Miktar + Miktar;
                var yeniMaliyet = yeniMiktar == 0 ? 0 : toplamTutar / yeniMiktar;

                ozet.Miktar = yeniMiktar;
                ozet.OrtalamaMaliyet = Math.Round(yeniMaliyet, 4);
            }
            else // Satış
            {
                ozet.Miktar -= Miktar;
            }

            // Stok hareket kayıt et
            _db.StokHareketler.Add(new StokHareket
            {
                Id = Guid.NewGuid(),
                UrunId = UrunId,
                DepoId = DepoId,
                Tarih = belge.Tarih,
                IslemTuru = IsGiris ? "Giris" : "Cikis",
                Miktar = Miktar,
                BirimFiyat = IsGiris ? BirimFiyat : null,
                Aciklama = $"Belge {belge.No} - {belge.BelgeTuru}"
            });
        }
    }
}