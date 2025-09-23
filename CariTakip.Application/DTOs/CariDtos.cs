using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.ComponentModel.DataAnnotations;

namespace CariTakip.Application.DTOs;

public record CariDto(Guid Id, string Unvan, string? Telefon, string? Email, string? VergiNo, string? Adres);

public class CariCreateDto
{
    [Required, MaxLength(200)]
    public string Unvan { get; set; } = default!;

    [Phone]
    public string? Telefon { get; set; }

    [EmailAddress]
    public string? Email { get; set; }

    public string? VergiNo { get; set; }
    public string? Adres { get; set; }
}

public class CariUpdateDto : CariCreateDto { }
