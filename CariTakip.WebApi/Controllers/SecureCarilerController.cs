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
public class SecureCarilerController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICacheService _cache;
    private readonly ISecurityService _security;
    private readonly ILogger<SecureCarilerController> _logger;

    public SecureCarilerController(
        AppDbContext db,
        ICacheService cache,
        ISecurityService security,
        ILogger<SecureCarilerController> logger)
    {
        _db = db;
        _cache = cache;
        _security = security;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Liste(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? sort = "unvan",
        [FromQuery] string? order = "asc")
    {
        // Input validation & sanitization
        page = Math.Max(1, page);
        pageSize = Math.Min(Math.Max(1, pageSize), 100);

        if (!string.IsNullOrEmpty(search) && !_security.IsValidInput(search))
        {
            return BadRequest(new { message = "Arama metni geçersiz karakterler içeriyor." });
        }

        var allowedSortFields = new[] { "unvan", "telefon", "email", "vergino" };
        if (!allowedSortFields.Contains(sort?.ToLower()))
        {
            sort = "unvan";
        }

        var cacheKey = $"cariler_page_{page}_size_{pageSize}_search_{search ?? "null"}_sort_{sort}_order_{order}";
        var cached = await _cache.GetAsync<object>(cacheKey);

        if (cached != null)
        {
            return Ok(cached);
        }

        var query = _db.Cariler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var sanitizedSearch = _security.SanitizeInput(search).ToLower();
            query = query.Where(x =>
                x.Unvan.ToLower().Contains(sanitizedSearch) ||
                (x.Telefon != null && x.Telefon.ToLower().Contains(sanitizedSearch)) ||
                (x.Email != null && x.Email.ToLower().Contains(sanitizedSearch)) ||
                (x.VergiNo != null && x.VergiNo.ToLower().Contains(sanitizedSearch)));
        }

        // Dynamic sorting with security
        query = (sort?.ToLower(), order?.ToLower()) switch
        {
            ("telefon", "desc") => query.OrderByDescending(x => x.Telefon),
            ("telefon", _) => query.OrderBy(x => x.Telefon),
            ("email", "desc") => query.OrderByDescending(x => x.Email),
            ("email", _) => query.OrderBy(x => x.Email),
            ("vergino", "desc") => query.OrderByDescending(x => x.VergiNo),
            ("vergino", _) => query.OrderBy(x => x.VergiNo),
            ("unvan", "desc") => query.OrderByDescending(x => x.Unvan),
            _ => query.OrderBy(x => x.Unvan)
        };

        var totalCount = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize)
                           .Take(pageSize)
                           .Select(x => new CariDto(x.Id, x.Unvan, x.Telefon, x.Email, x.VergiNo, x.Adres))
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

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Getir(Guid id, [FromQuery] bool includeHareketler = false)
    {
        if (!_security.IsValidGuid(id.ToString()))
        {
            return BadRequest(new { message = "Geçersiz ID formatı." });
        }

        var cacheKey = $"cari_{id}_include_{includeHareketler}";
        var cached = await _cache.GetAsync<object>(cacheKey);

        if (cached != null)
        {
            return Ok(cached);
        }

        if (includeHareketler)
        {
            var cariDetay = await _db.Cariler
                .AsNoTracking()
                .Include(x => x.Hareketler.OrderByDescending(h => h.Tarih).Take(50)) // Son 50 hareket
                .FirstOrDefaultAsync(x => x.Id == id);

            if (cariDetay == null) return NotFound();

            var dto = new CariDto(cariDetay.Id, cariDetay.Unvan, cariDetay.Telefon, cariDetay.Email, cariDetay.VergiNo, cariDetay.Adres);
            var hareketler = cariDetay.Hareketler
                .Select(h => new CariHareketDto(h.Id, h.CariId, h.Tarih, h.Tutar, h.IslemTuru, h.Aciklama))
                .ToList();

            var result = new { cari = dto, hareketler };
            await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(15));
            return Ok(result);
        }
        else
        {
            var c = await _db.Cariler.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new CariDto(x.Id, x.Unvan, x.Telefon, x.Email, x.VergiNo, x.Adres))
                .FirstOrDefaultAsync();

            if (c == null) return NotFound();

            await _cache.SetAsync(cacheKey, c, TimeSpan.FromMinutes(30));
            return Ok(c);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Ekle([FromBody] CariCreateDto dto)
    {
        // Input validation
        if (!_security.IsValidInput(dto.Unvan))
        {
            return BadRequest(new { message = "Ünvan geçersiz karakterler içeriyor." });
        }

        if (!string.IsNullOrEmpty(dto.Email) && !IsValidEmail(dto.Email))
        {
            return BadRequest(new { message = "Geçersiz email formatı." });
        }

        // Duplicate check
        var existingCari = await _db.Cariler.AsNoTracking()
            .AnyAsync(x => x.Unvan.ToLower() == dto.Unvan.ToLower().Trim() ||
                          (!string.IsNullOrEmpty(dto.VergiNo) && x.VergiNo == dto.VergiNo.Trim()));

        if (existingCari)
        {
            return BadRequest(new { message = "Bu ünvan veya vergi numarası zaten kayıtlı." });
        }

        var c = new Cari
        {
            Id = Guid.NewGuid(),
            Unvan = _security.SanitizeInput(dto.Unvan).Trim(),
            Telefon = string.IsNullOrWhiteSpace(dto.Telefon) ? null : _security.SanitizeInput(dto.Telefon).Trim(),
            Email = string.IsNullOrWhiteSpace(dto.Email) ? null : _security.SanitizeInput(dto.Email).Trim().ToLower(),
            VergiNo = string.IsNullOrWhiteSpace(dto.VergiNo) ? null : _security.SanitizeInput(dto.VergiNo).Trim(),
            Adres = string.IsNullOrWhiteSpace(dto.Adres) ? null : _security.SanitizeInput(dto.Adres).Trim()
        };

        _db.Cariler.Add(c);
        await _db.SaveChangesAsync();

        // Cache invalidation
        await _cache.RemoveByPatternAsync("cariler_");

        var result = new CariDto(c.Id, c.Unvan, c.Telefon, c.Email, c.VergiNo, c.Adres);
        _logger.LogInformation("Yeni cari eklendi: {CariId} - {Unvan}", c.Id, c.Unvan);
        return CreatedAtAction(nameof(Getir), new { id = c.Id }, result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Guncelle(Guid id, [FromBody] CariUpdateDto dto)
    {
        if (!_security.IsValidGuid(id.ToString()))
        {
            return BadRequest(new { message = "Geçersiz ID formatı." });
        }

        if (!_security.IsValidInput(dto.Unvan))
        {
            return BadRequest(new { message = "Ünvan geçersiz karakterler içeriyor." });
        }

        if (!string.IsNullOrEmpty(dto.Email) && !IsValidEmail(dto.Email))
        {
            return BadRequest(new { message = "Geçersiz email formatı." });
        }

        var c = await _db.Cariler.FindAsync(id);
        if (c == null) return NotFound();

        // Duplicate check (exclude current record)
        var existingCari = await _db.Cariler.AsNoTracking()
            .AnyAsync(x => x.Id != id &&
                          (x.Unvan.ToLower() == dto.Unvan.ToLower().Trim() ||
                           (!string.IsNullOrEmpty(dto.VergiNo) && x.VergiNo == dto.VergiNo.Trim())));

        if (existingCari)
        {
            return BadRequest(new { message = "Bu ünvan veya vergi numarası başka bir cari tarafından kullanılıyor." });
        }

        c.Unvan = _security.SanitizeInput(dto.Unvan).Trim();
        c.Telefon = string.IsNullOrWhiteSpace(dto.Telefon) ? null : _security.SanitizeInput(dto.Telefon).Trim();
        c.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : _security.SanitizeInput(dto.Email).Trim().ToLower();
        c.VergiNo = string.IsNullOrWhiteSpace(dto.VergiNo) ? null : _security.SanitizeInput(dto.VergiNo).Trim();
        c.Adres = string.IsNullOrWhiteSpace(dto.Adres) ? null : _security.SanitizeInput(dto.Adres).Trim();

        await _db.SaveChangesAsync();

        // Cache invalidation
        await _cache.RemoveAsync($"cari_{id}_include_false");
        await _cache.RemoveAsync($"cari_{id}_include_true");
        await _cache.RemoveByPatternAsync("cariler_");

        _logger.LogInformation("Cari güncellendi: {CariId} - {Unvan}", c.Id, c.Unvan);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Sil(Guid id)
    {
        if (!_security.IsValidGuid(id.ToString()))
        {
            return BadRequest(new { message = "Geçersiz ID formatı." });
        }

        // Check if cari has movements
        var hasHareketler = await _db.CariHareketler.AsNoTracking()
            .AnyAsync(x => x.CariId == id);

        if (hasHareketler)
        {
            return BadRequest(new
            {
                message = "Bu carinin hareketleri bulunduğu için silinemez."
            });
        }

        var c = await _db.Cariler.FindAsync(id);
        if (c == null) return NotFound();

        _db.Cariler.Remove(c);
        await _db.SaveChangesAsync();

        // Cache invalidation
        await _cache.RemoveAsync($"cari_{id}_include_false");
        await _cache.RemoveAsync($"cari_{id}_include_true");
        await _cache.RemoveByPatternAsync("cariler_");
        await _cache.RemoveByPatternAsync($"bakiye_{id}");

        _logger.LogInformation("Cari silindi: {CariId} - {Unvan}", c.Id, c.Unvan);
        return NoContent();
    }

    [HttpGet("{id:guid}/bakiye")]
    [AllowAnonymous]
    public async Task<IActionResult> Bakiye(Guid id)
    {
        if (!_security.IsValidGuid(id.ToString()))
        {
            return BadRequest(new { message = "Geçersiz ID formatı." });
        }

        var cacheKey = $"bakiye_{id}";
        var cached = await _cache.GetAsync<BakiyeDto>(cacheKey);

        if (cached != null)
        {
            return Ok(cached);
        }

        var cari = await _db.Cariler.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Unvan })
            .FirstOrDefaultAsync();

        if (cari == null) return NotFound(new { message = "Cari bulunamadı." });

        var bakiye = await _db.CariHareketler.AsNoTracking()
            .Where(x => x.CariId == id)
            .GroupBy(x => x.IslemTuru)
            .Select(g => new { IslemTuru = g.Key, Toplam = g.Sum(x => x.Tutar) })
            .ToListAsync();

        decimal borc = bakiye.Where(x => x.IslemTuru == "Borç").Sum(x => x.Toplam);
        decimal alacak = bakiye.Where(x => x.IslemTuru == "Alacak").Sum(x => x.Toplam);
        decimal netBakiye = borc - alacak;

        var result = new BakiyeDto(cari.Id, cari.Unvan, netBakiye);
        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(5));

        return Ok(result);
    }

    [HttpGet("{id:guid}/ekstre")]
    [AllowAnonymous]
    public async Task<IActionResult> Ekstre(
        Guid id,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int limit = 1000)
    {
        if (!_security.IsValidGuid(id.ToString()))
        {
            return BadRequest(new { message = "Geçersiz ID formatı." });
        }

        limit = Math.Min(limit, 5000); // Max 5000 records

        var cacheKey = $"ekstre_{id}_{from?.ToString("yyyyMMdd") ?? "null"}_{to?.ToString("yyyyMMdd") ?? "null"}_{limit}";
        var cached = await _cache.GetAsync<EkstreResponse>(cacheKey);

        if (cached != null)
        {
            return Ok(cached);
        }

        var cari = await _db.Cariler.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Unvan })
            .FirstOrDefaultAsync();

        if (cari == null) return NotFound(new { message = "Cari bulunamadı." });

        var query = _db.CariHareketler.AsNoTracking().Where(x => x.CariId == id);

        if (from.HasValue) query = query.Where(x => x.Tarih >= from.Value);
        if (to.HasValue) query = query.Where(x => x.Tarih <= to.Value);

        var hareketler = await query
            .OrderBy(x => x.Tarih)
            .Take(limit)
            .Select(x => new { x.Tarih, x.IslemTuru, x.Tutar, x.Aciklama })
            .ToListAsync();

        decimal runningBalance = 0;
        var satirlar = new List<EkstreSatirDto>();

        foreach (var h in hareketler)
        {
            runningBalance += (h.IslemTuru == "Borç" ? h.Tutar : -h.Tutar);
            satirlar.Add(new EkstreSatirDto(h.Tarih, h.IslemTuru, h.Tutar, h.Aciklama, runningBalance));
        }

        decimal toplamBorc = hareketler.Where(x => x.IslemTuru == "Borç").Sum(x => x.Tutar);
        decimal toplamAlacak = hareketler.Where(x => x.IslemTuru == "Alacak").Sum(x => x.Tutar);

        var result = new EkstreResponse(
            cari.Id,
            cari.Unvan,
            from,
            to,
            toplamBorc,
            toplamAlacak,
            toplamBorc - toplamAlacak,
            satirlar
        );

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(15));
        return Ok(result);
    }

    // Bulk cari bakiyelerini getir
    [HttpPost("bakiyeler")]
    [AllowAnonymous]
    public async Task<IActionResult> TopluBakiye([FromBody] List<Guid> cariIds)
    {
        if (cariIds == null || !cariIds.Any() || cariIds.Count > 100)
        {
            return BadRequest(new { message = "Geçersiz veri. Maksimum 100 cari sorgulanabilir." });
        }

        // Validate all GUIDs
        if (cariIds.Any(id => !_security.IsValidGuid(id.ToString())))
        {
            return BadRequest(new { message = "Geçersiz ID formatları tespit edildi." });
        }

        var cacheKey = $"bulk_bakiye_{string.Join("_", cariIds.Take(10))}_{cariIds.Count}";
        var cached = await _cache.GetAsync<List<BakiyeDto>>(cacheKey);

        if (cached != null)
        {
            return Ok(cached);
        }

        var cariler = await _db.Cariler.AsNoTracking()
            .Where(x => cariIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Unvan })
            .ToListAsync();

        var bakiyeler = await _db.CariHareketler.AsNoTracking()
            .Where(x => cariIds.Contains(x.CariId))
            .GroupBy(x => new { x.CariId, x.IslemTuru })
            .Select(g => new { g.Key.CariId, g.Key.IslemTuru, Toplam = g.Sum(x => x.Tutar) })
            .ToListAsync();

        var result = cariler.Select(c =>
        {
            var borc = bakiyeler.Where(b => b.CariId == c.Id && b.IslemTuru == "Borç").Sum(b => b.Toplam);
            var alacak = bakiyeler.Where(b => b.CariId == c.Id && b.IslemTuru == "Alacak").Sum(b => b.Toplam);
            return new BakiyeDto(c.Id, c.Unvan, borc - alacak);
        }).ToList();

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromMinutes(10));
        return Ok(result);
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }
}