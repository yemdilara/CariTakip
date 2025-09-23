 using CariTakip.Domain.Entities;
    using CariTakip.Infrastructure.Data;
    using global::CariTakip.Domain.Entities;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.EntityFrameworkCore;

namespace CariTakip.WebApi.Controllers
{
   

    [ApiController]
    [Route("api/yonetim")]
    public class YonetimController : ControllerBase
    {
        private readonly AppDbContext _db;
        public YonetimController(AppDbContext db)
        {
            _db = db;
        }

        [HttpPost("urun")]
        public async Task<IActionResult> UrunEkle([FromBody] Urun u)
        {
            _db.Urunler.Add(u);
            await _db.SaveChangesAsync();
            return Ok(u);
        }

        [HttpGet("urunler")]
        public async Task<IActionResult> UrunleriListele()
        {
            var liste = await _db.Urunler.AsNoTracking().ToListAsync();
            return Ok(liste);
        }
    }

}
