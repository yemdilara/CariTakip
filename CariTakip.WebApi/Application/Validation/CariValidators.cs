
    using FluentValidation;
    using global::CariTakip.Application.DTOs; 
    namespace CariTakip.WebApi.Application.Validation 
    
{


    

    public class CariCreateDtoValidator : AbstractValidator<CariCreateDto>
    {
        public CariCreateDtoValidator()
        {
            RuleFor(x => x.Unvan)
                .NotEmpty().WithMessage("Ünvan zorunludur.")
                .MaximumLength(200).WithMessage("Ünvan en fazla 200 karakter olmalı.");

            RuleFor(x => x.Email)
                .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email))
                .WithMessage("Email formatı hatalı.");
        }
    }

    public class CariUpdateDtoValidator : AbstractValidator<CariUpdateDto>
    {
        public CariUpdateDtoValidator()
        {
            Include(new CariCreateDtoValidator());
        }
    }

}
