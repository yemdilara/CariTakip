using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Barcode;

public class BarcodeGenerateRequestDto
{
    public string Code { get; set; } = default!;
    public string Format { get; set; } = "Code128"; // Code128, QRCode, EAN13
    public int Width { get; set; } = 300;
    public int Height { get; set; } = 100;
}

public class BarcodeReadRequestDto
{
    public string ImageBase64 { get; set; } = default!;
}

public class BarcodeReadResponseDto
{
    public bool Success { get; set; }
    public string? Text { get; set; }
    public string? Format { get; set; }
    public List<UrunDto>? Products { get; set; }
}

public class ProductBarcodeUpdateDto
{
    public string Barcode { get; set; } = default!;
}