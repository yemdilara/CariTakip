using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CariTakip.Infrastructure.Data;
using CariTakip.Domain.Entities;
using CariTakip.Application.DTOs;
using System.Globalization;

namespace CariTakip.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CarilerController : ControllerBase
{
    private readonly AppDbContext _db;
    public CarilerController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Liste(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? sort = "unvan",
        [FromQuery] string? order = "asc")
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var q = _db.Cariler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(x =>
                x.Unvan.ToLower().Contains(s) ||
                (x.Telefon != null && x.Telefon.ToLower().Contains(s)) ||
                (x.Email != null && x.Email.ToLower().Contains(s)));
        }

        q = (sort?.ToLower(), order?.ToLower()) switch
        {
            ("telefon", "desc") => q.OrderByDescending(x => x.Telefon),
            ("telefon", _) => q.OrderBy(x => x.Telefon),
            ("email", "desc") => q.OrderByDescending(x => x.Email),
            ("email", _) => q.OrderBy(x => x.Email),
            ("unvan", "desc") => q.OrderByDescending(x => x.Unvan),
            _ => q.OrderBy(x => x.Unvan)
        };

        var total = await q.CountAsync();
        var items = await q.Skip((page - 1) * pageSize)
                           .Take(pageSize)
                           .Select(x => new CariDto(x.Id, x.Unvan, x.Telefon, x.Email, x.VergiNo, x.Adres))
                           .ToListAsync();

        return Ok(new { items, page, pageSize, totalCount = total });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Getir(Guid id, [FromQuery] bool includeHareketler = false)
    {
        if (includeHareketler)
        {
            var cariDetay = await _db.Cariler
                .AsNoTracking()
                .Include(x => x.Hareketler)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (cariDetay is null) return NotFound();

            var dto = new CariDto(cariDetay.Id, cariDetay.Unvan, cariDetay.Telefon, cariDetay.Email, cariDetay.VergiNo, cariDetay.Adres);
            var hareketler = cariDetay.Hareketler
                .OrderByDescending(h => h.Tarih)
                .Select(h => new
                {
                    h.Id,
                    h.CariId,
                    h.Tarih,
                    h.Tutar,
                    h.IslemTuru,
                    h.Aciklama
                });

            return Ok(new { cari = dto, hareketler });
        }
        else
        {
            var c = await _db.Cariler.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new CariDto(x.Id, x.Unvan, x.Telefon, x.Email, x.VergiNo, x.Adres))
                .FirstOrDefaultAsync();

            return c is null ? NotFound() : Ok(c);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Ekle([FromBody] CariCreateDto dto)
    {
        var c = new Cari
        {
            Id = Guid.NewGuid(),
            Unvan = dto.Unvan.Trim(),
            Telefon = string.IsNullOrWhiteSpace(dto.Telefon) ? null : dto.Telefon.Trim(),
            Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
            VergiNo = string.IsNullOrWhiteSpace(dto.VergiNo) ? null : dto.VergiNo.Trim(),
            Adres = string.IsNullOrWhiteSpace(dto.Adres) ? null : dto.Adres.Trim()
        };

        _db.Cariler.Add(c);
        await _db.SaveChangesAsync();

        var result = new CariDto(c.Id, c.Unvan, c.Telefon, c.Email, c.VergiNo, c.Adres);
        return CreatedAtAction(nameof(Getir), new { id = c.Id }, result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Guncelle(Guid id, [FromBody] CariUpdateDto dto)
    {
        var c = await _db.Cariler.FindAsync(id);
        if (c is null) return NotFound();

        c.Unvan = dto.Unvan.Trim();
        c.Telefon = string.IsNullOrWhiteSpace(dto.Telefon) ? null : dto.Telefon.Trim();
        c.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim();
        c.VergiNo = string.IsNullOrWhiteSpace(dto.VergiNo) ? null : dto.VergiNo.Trim();
        c.Adres = string.IsNullOrWhiteSpace(dto.Adres) ? null : dto.Adres.Trim();

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Sil(Guid id)
    {
        var c = await _db.Cariler.FindAsync(id);
        if (c is null) return NotFound();

        _db.Cariler.Remove(c);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:guid}/bakiye")]
    public async Task<IActionResult> Bakiye(Guid id)
    {
        var cari = await _db.Cariler.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Unvan })
            .FirstOrDefaultAsync();

        if (cari is null) return NotFound(new { message = "Cari bulunamadı." });

        var hareketler = await _db.CariHareketler.AsNoTracking()
            .Where(x => x.CariId == id)
            .Select(x => new { x.IslemTuru, x.Tutar })
            .ToListAsync();

        decimal borc = hareketler.Where(x => x.IslemTuru == "Borç").Sum(x => x.Tutar);
        decimal alacak = hareketler.Where(x => x.IslemTuru == "Alacak").Sum(x => x.Tutar);
        decimal bakiye = borc - alacak;

        return Ok(new BakiyeDto(cari.Id, cari.Unvan, bakiye));
    }

    [HttpGet("{id:guid}/ekstre")]
    public async Task<IActionResult> Ekstre(Guid id, [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null)
    {
        var cari = await _db.Cariler.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Unvan })
            .FirstOrDefaultAsync();

        if (cari is null) return NotFound(new { message = "Cari bulunamadı." });

        var q = _db.CariHareketler.AsNoTracking().Where(x => x.CariId == id);

        if (from.HasValue) q = q.Where(x => x.Tarih >= from.Value);
        if (to.HasValue) q = q.Where(x => x.Tarih <= to.Value);

        var liste = await q
            .OrderBy(x => x.Tarih)
            .Select(x => new { x.Tarih, x.IslemTuru, x.Tutar, x.Aciklama })
            .ToListAsync();

        decimal running = 0;
        var satirlar = new List<EkstreSatirDto>(liste.Count);

        foreach (var h in liste)
        {
            running += (h.IslemTuru == "Borç" ? h.Tutar : -h.Tutar);
            satirlar.Add(new EkstreSatirDto(h.Tarih, h.IslemTuru, h.Tutar, h.Aciklama, running));
        }

        decimal toplamBorc = liste.Where(x => x.IslemTuru == "Borç").Sum(x => x.Tutar);
        decimal toplamAlacak = liste.Where(x => x.IslemTuru == "Alacak").Sum(x => x.Tutar);

        var resp = new EkstreResponse(
            cari.Id,
            cari.Unvan,
            from,
            to,
            toplamBorc,
            toplamAlacak,
            toplamBorc - toplamAlacak,
            satirlar
        );

        return Ok(resp);
    }
}
