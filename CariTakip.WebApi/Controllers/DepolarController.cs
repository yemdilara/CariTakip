using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CariTakip.Infrastructure.Data;
using CariTakip.Domain.Entities;
using CariTakip.Application.DTOs;

namespace CariTakip.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DepolarController : ControllerBase
{
    private readonly AppDbContext _db;
    public DepolarController(AppDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Ekle([FromBody] DepoCreateDto dto)
    {
        var d = new Depo { Id = Guid.NewGuid(), Kod = dto.Kod.Trim(), Ad = dto.Ad.Trim() };
        _db.Depolar.Add(d);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Getir), new { id = d.Id }, new DepoDto(d.Id, d.Kod, d.Ad));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Getir(Guid id)
    {
        var d = await _db.Depolar.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return d is null ? NotFound() : Ok(new DepoDto(d.Id, d.Kod, d.Ad));
    }

    [HttpGet]
    public async Task<IActionResult> Liste([FromQuery] string? search = null)
    {
        var q = _db.Depolar.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(x => x.Kod.ToLower().Contains(s) || x.Ad.ToLower().Contains(s));
        }
        var list = await q.OrderBy(x => x.Kod).Select(x => new DepoDto(x.Id, x.Kod, x.Ad)).ToListAsync();
        return Ok(list);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Guncelle(Guid id, [FromBody] DepoUpdateDto dto)
    {
        var d = await _db.Depolar.FindAsync(id);
        if (d is null) return NotFound();
        d.Ad = dto.Ad.Trim();
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Sil(Guid id)
    {
        var d = await _db.Depolar.FindAsync(id);
        if (d is null) return NotFound();
        _db.Depolar.Remove(d);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
