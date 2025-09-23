using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CariTakip.Infrastructure.Data;
using CariTakip.Domain.Entities;
using CariTakip.Application.DTOs;
using System.Globalization;

namespace CariTakip.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StokHareketlerController : ControllerBase
{
    private readonly AppDbContext _db;
    public StokHareketlerController(AppDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Ekle([FromBody] StokHareketCreateDto dto)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();

        var ozet = await _db.StokOzetler
            .SingleOrDefaultAsync(x => x.UrunId == dto.UrunId && x.DepoId == dto.DepoId);

        if (ozet is null)
        {
            ozet = new StokOzet
            {
                Id = Guid.NewGuid(),
                UrunId = dto.UrunId,
                DepoId = dto.DepoId,
                Miktar = 0,
                OrtalamaMaliyet = 0
            };
            _db.StokOzetler.Add(ozet);
            await _db.SaveChangesAsync();
        }

    
        var tur = (dto.IslemTuru ?? "").Trim().ToLower(new System.Globalization.CultureInfo("tr-TR"));

        if (tur.StartsWith("g")) 
        {
            var birimFiyat = dto.BirimFiyat!.Value;
            var mevcutMiktar = ozet.Miktar;
            var mevcutMaliyet = ozet.OrtalamaMaliyet;

            var toplamTutar = mevcutMiktar * mevcutMaliyet + dto.Miktar * birimFiyat;
            var yeniMiktar = mevcutMiktar + dto.Miktar;
            var yeniMaliyet = yeniMiktar == 0 ? 0 : toplamTutar / yeniMiktar;

            ozet.Miktar = yeniMiktar;
            ozet.OrtalamaMaliyet = Math.Round(yeniMaliyet, 2);
        }
        else 
        {
            if (ozet.Miktar < dto.Miktar)
                return BadRequest(new { title = "Yetersiz stok", detail = "Çıkış miktarı eldeki miktardan fazla." });

            ozet.Miktar -= dto.Miktar;
           
        }

   
        var h = new StokHareket
        {
            Id = Guid.NewGuid(),
            UrunId = dto.UrunId,
            DepoId = dto.DepoId,
            Tarih = DateTime.UtcNow,
            IslemTuru = tur.StartsWith("g") ? "Giris" : "Cikis",
            Miktar = dto.Miktar,
            BirimFiyat = dto.BirimFiyat,
            Aciklama = dto.Aciklama
        };
        _db.StokHareketler.Add(h);

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return CreatedAtAction(nameof(Getir), new { id = h.Id }, h);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Getir(Guid id)
    {
        var hareket = await _db.StokHareketler.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return hareket is null ? NotFound() : Ok(hareket);
    }

    [HttpGet("cari-ozet")]
    public async Task<IActionResult> CariOzet([FromQuery] Guid urunId, [FromQuery] Guid depoId)
    {
        var ozet = await _db.StokOzetler.AsNoTracking()
            .Where(x => x.UrunId == urunId && x.DepoId == depoId)
            .Select(x => new StokOzetDto(x.UrunId, x.DepoId, x.Miktar, x.OrtalamaMaliyet))
            .FirstOrDefaultAsync();

        return ozet is null ? NotFound() : Ok(ozet);
    }

    [HttpGet("ozet")]
    public async Task<IActionResult> GenelOzet([FromQuery] Guid? urunId = null, [FromQuery] Guid? depoId = null)
    {
        var q = _db.StokOzetler.AsNoTracking();

        if (urunId.HasValue) q = q.Where(x => x.UrunId == urunId.Value);
        if (depoId.HasValue) q = q.Where(x => x.DepoId == depoId.Value);

        var list = await q.Select(x => new StokOzetDto(x.UrunId, x.DepoId, x.Miktar, x.OrtalamaMaliyet)).ToListAsync();
        return Ok(list);
    }
}

