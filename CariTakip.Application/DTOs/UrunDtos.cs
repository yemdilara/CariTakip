using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.ComponentModel.DataAnnotations;

namespace CariTakip.Application.DTOs;

public record UrunDto(Guid Id, string Kod, string Ad, string? Barkod, string Birim, bool Aktif, DateTime CreatedAt);

public class UrunCreateDto
{
    [Required, MaxLength(50)]
    public string Kod { get; set; } = default!;

    [Required, MaxLength(150)]
    public string Ad { get; set; } = default!;

    [MaxLength(100)]
    public string? Barkod { get; set; }

    [Required, MaxLength(20)]
    public string Birim { get; set; } = "Adet";

    public bool Aktif { get; set; } = true;
}

public class UrunUpdateDto
{
    [Required, MaxLength(150)]
    public string Ad { get; set; } = default!;

    [MaxLength(100)]
    public string? Barkod { get; set; }

    [Required, MaxLength(20)]
    public string Birim { get; set; } = "Adet";

    public bool Aktif { get; set; } = true;
}
