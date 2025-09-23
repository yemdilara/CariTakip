using FluentValidation;
using Microsoft.EntityFrameworkCore;
using CariTakip.Infrastructure.Data;
using CariTakip.Application.DTOs;
using System.Globalization;

namespace CariTakip.WebApi.Application.Validation;

public class StokHareketCreateDtoValidator : AbstractValidator<StokHareketCreateDto>
{
    public StokHareketCreateDtoValidator(AppDbContext db)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.UrunId).NotEmpty();
        RuleFor(x => x.DepoId).NotEmpty();

        RuleFor(x => x.IslemTuru)
            .NotEmpty()
            .Must(s =>
            {
                var t = (s ?? "").Trim().ToLower(new CultureInfo("tr-TR"));
                return t == "giris" || t == "giriş" || t == "cikis" || t == "çıkış";
            })
            .WithMessage("İşlem türü 'Giris' veya 'Cikis' olmalı.");

        RuleFor(x => x.Miktar).GreaterThan(0);

        When(x => (x.IslemTuru ?? "").Trim().StartsWith("G", true, new CultureInfo("tr-TR")), () =>
        {
            RuleFor(x => x.BirimFiyat).NotNull().GreaterThan(0).WithMessage("Giriş hareketinde BirimFiyat > 0 olmalı.");
        });

        // ID'lerin varlığı (async)
        RuleFor(x => x.UrunId)
            .MustAsync(async (id, ct) => await db.Urunler.AsNoTracking().AnyAsync(u => u.Id == id, ct))
            .WithMessage("Urun bulunamadı.");
        RuleFor(x => x.DepoId)
            .MustAsync(async (id, ct) => await db.Depolar.AsNoTracking().AnyAsync(d => d.Id == id, ct))
            .WithMessage("Depo bulunamadı.");
    }
}
