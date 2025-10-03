using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Validation;

public class ValidationResultDto
{
    public bool IsValid { get; set; }
    public List<ValidationErrorDto> Errors { get; set; } = new();
    public List<ValidationWarningDto> Warnings { get; set; } = new();
}

public class ValidationErrorDto
{
    public string Field { get; set; } = default!;
    public string Message { get; set; } = default!;
    public string Code { get; set; } = default!;
}

public class ValidationWarningDto
{
    public string Message { get; set; } = default!;
    public string Code { get; set; } = default!;
}