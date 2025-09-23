using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using CariTakip.Application.DTOs;
using CariTakip.Infrastructure.Data;

namespace CariTakip.WebApi.Application.Validation;

public class BelgeCreateDtoValidator : AbstractValidator<BelgeCreateDto>
{
    public BelgeCreateDtoValidator(AppDbContext db)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.BelgeTuru)
            .NotEmpty()
            .Must(t =>
            {
                var s = (t ?? "").Trim().ToLower(new CultureInfo("tr-TR"));
                return s == "satis" || s == "satış" || s == "alis" || s == "alış";
            })
            .WithMessage("Belge türü 'Satis' veya 'Alis' olmalı.");

        RuleFor(x => x.CariId)
            .NotEmpty()
            .MustAsync(async (id, ct) => await db.Cariler.AsNoTracking().AnyAsync(c => c.Id == id, ct))
            .WithMessage("Cari bulunamadı.");

        RuleFor(x => x.Satirlar)
            .NotEmpty().WithMessage("En az bir satır olmalı.");

        RuleForEach(x => x.Satirlar).ChildRules(s =>
        {
            s.RuleFor(y => y.UrunId).NotEmpty()
             .MustAsync(async (id, ct) => await db.Urunler.AsNoTracking().AnyAsync(u => u.Id == id, ct))
             .WithMessage("Ürün bulunamadı.");

            s.RuleFor(y => y.DepoId).NotEmpty()
             .MustAsync(async (id, ct) => await db.Depolar.AsNoTracking().AnyAsync(d => d.Id == id, ct))
             .WithMessage("Depo bulunamadı.");

            s.RuleFor(y => y.Miktar).GreaterThan(0);
            s.RuleFor(y => y.BirimFiyat).GreaterThan(0);
        });
    }
}
