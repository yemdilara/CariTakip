

using FluentValidation;
using Microsoft.EntityFrameworkCore;
using CariTakip.Infrastructure.Data;
using CariTakip.Application.DTOs;

namespace CariTakip.WebApi.Application.Validation;

public class UrunCreateDtoValidator : AbstractValidator<UrunCreateDto>
{
    public UrunCreateDtoValidator(AppDbContext db)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Kod)
            .NotEmpty().WithMessage("Kod zorunludur.")
            .MaximumLength(50).WithMessage("Kod en fazla 50 karakter olmalı.")
            .MustAsync(async (kod, ct) =>
                !await db.Urunler.AsNoTracking().AnyAsync(u => u.Kod == kod, ct))
            .WithMessage("Bu Kod zaten kullanılıyor.");

        RuleFor(x => x.Ad)
            .NotEmpty().WithMessage("Ad zorunludur.")
            .MaximumLength(150).WithMessage("Ad en fazla 150 karakter olmalı.");

        RuleFor(x => x.Barkod)
            .MaximumLength(100).WithMessage("Barkod en fazla 100 karakter olmalı.");

        RuleFor(x => x.Birim)
            .NotEmpty().WithMessage("Birim zorunludur.")
            .MaximumLength(20).WithMessage("Birim en fazla 20 karakter olmalı.");
    }
}

public class UrunUpdateDtoValidator : AbstractValidator<UrunUpdateDto>
{
    public UrunUpdateDtoValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Ad)
            .NotEmpty().WithMessage("Ad zorunludur.")
            .MaximumLength(150).WithMessage("Ad en fazla 150 karakter olmalı.");

        RuleFor(x => x.Barkod)
            .MaximumLength(100).WithMessage("Barkod en fazla 100 karakter olmalı.");

        RuleFor(x => x.Birim)
            .NotEmpty().WithMessage("Birim zorunludur.")
            .MaximumLength(20).WithMessage("Birim en fazla 20 karakter olmalı.");
    }
}
