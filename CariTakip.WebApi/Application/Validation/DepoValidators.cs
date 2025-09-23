
using FluentValidation;
using global::CariTakip.Application.DTOs;
using global::CariTakip.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CariTakip.WebApi.Application.Validation;

public class DepoCreateDtoValidator : AbstractValidator<DepoCreateDto>
{
    public DepoCreateDtoValidator(AppDbContext db)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.Kod).NotEmpty().MaximumLength(50)
            .MustAsync(async (kod, ct) => !await db.Depolar.AsNoTracking().AnyAsync(d => d.Kod == kod.Trim(), ct))
            .WithMessage("Bu Depo Kodu zaten kullanılıyor.");
        RuleFor(x => x.Ad).NotEmpty().MaximumLength(150);
    }
}

public class DepoUpdateDtoValidator : AbstractValidator<DepoUpdateDto>
{
    public DepoUpdateDtoValidator()
    {
        RuleFor(x => x.Ad).NotEmpty().MaximumLength(150);
    }
}
