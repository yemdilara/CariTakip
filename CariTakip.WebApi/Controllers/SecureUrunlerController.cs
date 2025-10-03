using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using CariTakip.Infrastructure.Data;
using CariTakip.Domain.Entities;
using CariTakip.Application.DTOs;
using CariTakip.WebApi.Services;

namespace CariTakip.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("CriticalOperations")]
public class SecureUrunlerController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICacheService _cache;
    private readonly ISecurityService _security;
    private readonly ILogger<SecureUrunlerController> _logger;

    public SecureUrunlerController(
        AppDbContext db,
        ICacheService cache,
        ISecurityService security,
        ILogger<SecureUrunlerController> logger)
    {
        _db = db;
        _cache = cache;
        _security = security;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] UrunCreateDto dto)
    {
        if (!_security.IsValidInput(dto.Kod) || !_security.IsValidInput(dto.Ad))
        {
            return BadRequest(new { message = "Geçersiz karakter içeriği tespit edildi." });
        }

        var u = new Urun
        {
            Id = Guid.NewGuid(),
            Kod = _security.SanitizeInput(dto.Kod).Trim(),
            Ad = _security.SanitizeInput(dto.Ad).Trim(),
            Barkod = string.IsNullOrWhiteSpace(dto.Barkod) ? null : _security.SanitizeInput(dto.Barkod).Trim(),
            Birim = string.IsNullOrWhiteSpace(dto.Birim) ? "Adet" : _security.SanitizeInput(dto.Birim).Trim(),
            Aktif = dto.Aktif,
            CreatedAt = DateTime.UtcNow
        };

        _db.Urunler.Add(u);
        await _db.SaveChangesAsync();

        // Cache invalidation
        await _cache.RemoveByPatternAsync("urunler_");

        _logger.LogInformation("Yeni ürün oluşturuldu: {UrunId} - {UrunKod}", u.Id, u.Kod);
        return CreatedAtAction(nameof(Get), new { id = u.Id }, u);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous] // Okuma işlemleri için auth kaldırılabilir
    public async Task<IActionResult> Get(Guid id)
    {
        if (!_security.IsValidGuid(id.ToString()))
        {
            return BadRequest(new { message = "Geçersiz ID formatı." });
        }

        var cacheKey = $"urun_{id}";
        var cachedUrun = await _cache.GetAsync<Urun>(cacheKey);

        if (cachedUrun != null)
        {
            return Ok(cachedUrun);
        }

        var urun = await _db.Urunler.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (urun == null)
        {
            return NotFound();
        }

        await _cache.SetAsync(cacheKey, urun, TimeSpan.FromMinutes(30));
        return Ok(urun);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] bool? aktif = null)
    {
        // Input validation
        page = Math.Max(1, page);
        pageSize = Math.Min(Math.Max(1, pageSize), 100); // Max 100 per page

        if (!string.IsNullOrEmpty(search) && !_security.IsValidInput(search))
        {
            return BadRequest(new { message = "Arama metni geçersiz karakterler içeriyor." });
        }

        var cacheKey = $"urunler_page_{page}_size_{pageSize}_search_{search ?? "null"}_aktif_{aktif?.ToString() ?? "null"}";
        var cached = await _cache.GetAsync<object>(cacheKey);

        if (cached != null)
        {
            return Ok(cached);
        }

        var query = _db.Urunler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var sanitizedSearch = _security.SanitizeInput(search).ToLower();
            query = query.Where(x =>
                x.Kod.ToLower().Contains(sanitizedSearch) ||
                x.Ad.ToLower().Contains(sanitizedSearch) ||
                (x.Barkod != null && x.Barkod.ToLower().Contains(sanitizedSearch)));
        }

        if (aktif.HasValue)
        {
            query = query.Where(x => x.Aktif == aktif.Value);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.Kod)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new UrunDto(x.Id, x.Kod, x.Ad, x.Barkod, x.Birim, x.Aktif, x.CreatedAt))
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

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UrunUpdateDto dto)
    {
        if (!_security.IsValidGuid(id.ToString()))
        {
            return BadRequest(new { message = "Geçersiz ID formatı." });
        }

        if (!_security.IsValidInput(dto.Ad))
        {
            return BadRequest(new { message = "Ürün adı geçersiz karakterler içeriyor." });
        }

        var urun = await _db.Urunler.FindAsync(id);
        if (urun == null)
        {
            return NotFound(new { message = "Ürün bulunamadı." });
        }

        urun.Ad = _security.SanitizeInput(dto.Ad).Trim();
        urun.Barkod = string.IsNullOrWhiteSpace(dto.Barkod) ? null : _security.SanitizeInput(dto.Barkod).Trim();
        urun.Birim = string.IsNullOrWhiteSpace(dto.Birim) ? "Adet" : _security.SanitizeInput(dto.Birim).Trim();
        urun.Aktif = dto.Aktif;

        await _db.SaveChangesAsync();

        // Cache invalidation
        await _cache.RemoveAsync($"urun_{id}");
        await _cache.RemoveByPatternAsync("urunler_");

        _logger.LogInformation("Ürün güncellendi: {UrunId} - {UrunKod}", urun.Id, urun.Kod);
        return Ok(urun);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!_security.IsValidGuid(id.ToString()))
        {
            return BadRequest(new { message = "Geçersiz ID formatı." });
        }

        // Önce ürünün stok hareketleri var mı kontrol et
        var hasStokHareket = await _db.StokHareketler.AsNoTracking()
            .AnyAsync(x => x.UrunId == id);

        if (hasStokHareket)
        {
            return BadRequest(new
            {
                message = "Bu ürünün stok hareketleri bulunduğu için silinemez. Önce pasif yapabilirsiniz."
            });
        }

        var urun = await _db.Urunler.FindAsync(id);
        if (urun == null)
        {
            return NotFound();
        }

        _db.Urunler.Remove(urun);
        await _db.SaveChangesAsync();

        // Cache invalidation
        await _cache.RemoveAsync($"urun_{id}");
        await _cache.RemoveByPatternAsync("urunler_");

        _logger.LogInformation("Ürün silindi: {UrunId} - {UrunKod}", urun.Id, urun.Kod);
        return NoContent();
    }

    // Bulk Operations
    [HttpPost("bulk")]
    public async Task<IActionResult> BulkCreate([FromBody] List<UrunCreateDto> dtos)
    {
        if (dtos == null || !dtos.Any() || dtos.Count > 100) // Max 100 per request
        {
            return BadRequest(new { message = "Geçersiz veri. Maksimum 100 ürün eklenebilir." });
        }

        var urunler = new List<Urun>();
        var errors = new List<string>();

        for (int i = 0; i < dtos.Count; i++)
        {
            var dto = dtos[i];

            if (!_security.IsValidInput(dto.Kod) || !_security.IsValidInput(dto.Ad))
            {
                errors.Add($"Satır {i + 1}: Geçersiz karakter içeriği");
                continue;
            }

            // Duplicate kod check
            if (urunler.Any(x => x.Kod == dto.Kod) ||
                await _db.Urunler.AsNoTracking().AnyAsync(x => x.Kod == dto.Kod))
            {
                errors.Add($"Satır {i + 1}: '{dto.Kod}' kodu zaten kullanılıyor");
                continue;
            }

            urunler.Add(new Urun
            {
                Id = Guid.NewGuid(),
                Kod = _security.SanitizeInput(dto.Kod).Trim(),
                Ad = _security.SanitizeInput(dto.Ad).Trim(),
                Barkod = string.IsNullOrWhiteSpace(dto.Barkod) ? null : _security.SanitizeInput(dto.Barkod).Trim(),
                Birim = string.IsNullOrWhiteSpace(dto.Birim) ? "Adet" : _security.SanitizeInput(dto.Birim).Trim(),
                Aktif = dto.Aktif,
                CreatedAt = DateTime.UtcNow
            });
        }

        if (errors.Any())
        {
            return BadRequest(new { errors });
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            _db.Urunler.AddRange(urunler);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            // Cache invalidation
            await _cache.RemoveByPatternAsync("urunler_");

            _logger.LogInformation("{Count} ürün toplu olarak eklendi", urunler.Count);
            return Ok(new
            {
                message = $"{urunler.Count} ürün başarıyla eklendi.",
                createdIds = urunler.Select(x => x.Id).ToList()
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Toplu ürün ekleme hatası");
            return StatusCode(500, new { message = "Toplu ekleme sırasında hata oluştu." });
        }
    }

    // Stok Raporu
    [HttpGet("{id:guid}/stok-raporu")]
    [AllowAnonymous]
    public async Task<IActionResult> StokRaporu(Guid id)
    {
        if (!_security.IsValidGuid(id.ToString()))
        {
            return BadRequest(new { message = "Geçersiz ID formatı." });
        }

        var cacheKey = $"stok_raporu_{id}";
        var cached = await _cache.GetAsync<object>(cacheKey);

        if (cached != null)
        {
            return Ok(cached);
        }

        var urun = await _db.Urunler.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (urun == null)
        {
            return NotFound();
        }

        var stokOzetler = await _db.StokOzetler.AsNoTracking()
            .Include(x => x.Depo)
            .Where(x => x.UrunId == id)
            .Select(x => new
            {
                DepoId = x.DepoId,
                DepoKod = x.Depo.Kod,
                DepoAd = x.Depo.Ad,
                Miktar = x.Miktar,
                OrtalamaMaliyet = x.OrtalamaMaliyet,
                ToplamDeger = x.Miktar * x.OrtalamaMaliyet
            })
            .ToListAsync();

        var sonHareketler = await _db.StokHareketler.AsNoTracking()
            .Where(x => x.UrunId == id)
            .OrderByDescending(x => x.Tarih)
            .Take(10)
            .Select(x => new
            {
                x.Tarih,
                x.IslemTuru,
                x.Miktar,
                x.BirimFiyat,
                x.Aciklama
            })
            .ToListAsync();

        var result = new
        {
            urun = new { urun.Id, urun.Kod, urun.Ad, urun.Birim },
            toplamMiktar = stokOzetler.Sum(x => x.Miktar),
            toplamDeger = stokOzetler.Sum(x => x.ToplamDeger),
            depoDetay = stokOzetler,
            sonHareketler
        };

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(15));
        return Ok(result);
    }
}