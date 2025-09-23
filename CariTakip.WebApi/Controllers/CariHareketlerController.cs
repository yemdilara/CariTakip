using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CariTakip.Infrastructure.Data;
using CariTakip.Domain.Entities;
using CariTakip.Application.DTOs;

namespace CariTakip.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CariHareketlerController : ControllerBase
{
    private readonly AppDbContext _db;
    public CariHareketlerController(AppDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Ekle([FromBody] CariHareketCreateDto dto)
    {
        var c = await _db.Cariler.FindAsync(dto.CariId);
        if (c is null) return NotFound(new { message = "Cari bulunamadı." });

        var h = new CariHareket
        {
            Id = Guid.NewGuid(),
            CariId = dto.CariId,
            Tarih = DateTime.UtcNow,
            Tutar = dto.Tutar,
            IslemTuru = dto.IslemTuru,
            Aciklama = dto.Aciklama
        };

        _db.CariHareketler.Add(h);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Getir), new { id = h.Id }, h);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Getir(Guid id)
    {
        var hareket = await _db.CariHareketler
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        return hareket is null ? NotFound() : Ok(hareket);
    }

    [HttpGet("cari/{cariId:guid}")]
    public async Task<IActionResult> CariHareketleri(Guid cariId)
    {
        var hareketler = await _db.CariHareketler
            .AsNoTracking()
            .Where(x => x.CariId == cariId)
            .OrderByDescending(x => x.Tarih)
            .ToListAsync();

        return Ok(hareketler);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Guncelle(Guid id, [FromBody] CariHareketUpdateDto dto)
    {
        var h = await _db.CariHareketler.FindAsync(id);
        if (h is null) return NotFound();

        h.Tutar = dto.Tutar;
        h.IslemTuru = dto.IslemTuru;
        h.Aciklama = dto.Aciklama;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Sil(Guid id)
    {
        var h = await _db.CariHareketler.FindAsync(id);
        if (h is null) return NotFound();

        _db.CariHareketler.Remove(h);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
