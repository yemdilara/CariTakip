using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs;

public record DepoDto(Guid Id, string Kod, string Ad);
public class DepoCreateDto { public string Kod { get; set; } = default!; public string Ad { get; set; } = default!; }
public class DepoUpdateDto { public string Ad { get; set; } = default!; }
