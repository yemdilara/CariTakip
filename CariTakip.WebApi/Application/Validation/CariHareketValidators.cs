using FluentValidation;
using CariTakip.Application.DTOs;

namespace CariTakip.WebApi.Application.Validation;

public class CariHareketCreateDtoValidator : AbstractValidator<CariHareketCreateDto>
{
    public CariHareketCreateDtoValidator()
    {
        RuleFor(x => x.CariId).NotEmpty().WithMessage("Cari seçilmelidir.");
        RuleFor(x => x.Tutar).GreaterThan(0).WithMessage("Tutar 0'dan büyük olmalıdır.");
        RuleFor(x => x.IslemTuru)
            .NotEmpty().WithMessage("İşlem türü zorunludur.")
            .Must(x => x == "Borç" || x == "Alacak")
            .WithMessage("İşlem türü yalnızca 'Borç' veya 'Alacak' olabilir.");
    }
}

public class CariHareketUpdateDtoValidator : AbstractValidator<CariHareketUpdateDto>
{
    public CariHareketUpdateDtoValidator()
    {
        RuleFor(x => x.Tutar).GreaterThan(0);
        RuleFor(x => x.IslemTuru)
            .NotEmpty()
            .Must(x => x == "Borç" || x == "Alacak");
    }
}
