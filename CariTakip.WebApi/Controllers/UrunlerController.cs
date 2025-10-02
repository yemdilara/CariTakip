
using System;
using System.Threading.Tasks;
using Npgsql;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CariTakip.Infrastructure.Data;
using CariTakip.Domain.Entities;
using CariTakip.Application.DTOs;


namespace CariTakip.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UrunlerController : ControllerBase
{
    private readonly AppDbContext _db;
    public UrunlerController(AppDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] UrunCreateDto dto)
    {
        var u = new Urun
        {
            Id = Guid.NewGuid(),
            Kod = dto.Kod!.Trim(),
            Ad = dto.Ad!.Trim(),
            Barkod = string.IsNullOrWhiteSpace(dto.Barkod) ? null : dto.Barkod.Trim(),
            Birim = string.IsNullOrWhiteSpace(dto.Birim) ? "Adet" : dto.Birim.Trim(),
            Aktif = dto.Aktif,
            CreatedAt = DateTime.UtcNow
        };

        _db.Urunler.Add(u);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = u.Id }, u);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var urun = await _db.Urunler.FindAsync(id);
        return urun is null ? NotFound() : Ok(urun);
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search = null, [FromQuery] bool? aktif = null)
    {
        var q = _db.Urunler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(x => x.Kod.ToLower().Contains(s) || x.Ad.ToLower().Contains(s));
        }

        if (aktif.HasValue)
        {
            q = q.Where(x => x.Aktif == aktif.Value);
        }

        var list = await q.OrderBy(x => x.Kod).ToListAsync();
        return Ok(list);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UrunUpdateDto dto)
    {
        var urun = await _db.Urunler.FindAsync(id);
        if (urun is null)
            return NotFound(new { message = "Ürün bulunamadı." });

        urun.Ad = dto.Ad.Trim();
        urun.Barkod = string.IsNullOrWhiteSpace(dto.Barkod) ? null : dto.Barkod.Trim();
        urun.Birim = string.IsNullOrWhiteSpace(dto.Birim) ? "Adet" : dto.Birim.Trim();
        urun.Aktif = dto.Aktif;

        await _db.SaveChangesAsync();
        return Ok(urun);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var u = await _db.Urunler.FindAsync(id);
        if (u is null) return NotFound();

        _db.Urunler.Remove(u);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("/api/_diag")]
    public async Task<IActionResult> Diag([FromServices] IConfiguration cfg)
    {
        var cs = cfg.GetConnectionString("Default")!;
        var npg = new NpgsqlConnectionStringBuilder(cs);
        var count = await _db.Urunler.CountAsync();
        return Ok(new { database = npg.Database, host = npg.Host, port = npg.Port, urunCount = count });
    }
}