using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Application.DTOs.Mobile;

public class MobileLoginDto
{
    public string Username { get; set; } = default!;
    public string Password { get; set; } = default!;
    public string DeviceId { get; set; } = default!;
    public string DeviceType { get; set; } = default!;
    public string? DeviceName { get; set; }
    public string? AppVersion { get; set; }
    public string? PushToken { get; set; }
}

public class MobileLoginResponseDto
{
    public string Token { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
    public UserProfileDto User { get; set; } = default!;
    public MobileSyncDataDto SyncData { get; set; } = default!;
}

public class UserProfileDto
{
    public string UserId { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Role { get; set; } = default!;
    public List<string> Permissions { get; set; } = new();
}

public class LocationUpdateDto
{
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class MobileBelgeCreateDto
{
    public Guid CariId { get; set; }
    public string BelgeTuru { get; set; } = default!;
    public DateTime? Tarih { get; set; }
    public string? Aciklama { get; set; }
    public List<MobileBelgeSatirDto> Satirlar { get; set; } = new();
}

public class MobileBelgeSatirDto
{
    public Guid UrunId { get; set; }
    public Guid DepoId { get; set; }
    public decimal Miktar { get; set; }
    public decimal BirimFiyat { get; set; }
}

public class MobileStokHareketDto
{
    public Guid UrunId { get; set; }
    public Guid DepoId { get; set; }
    public string IslemTuru { get; set; } = default!;
    public decimal Miktar { get; set; }
    public decimal? BirimFiyat { get; set; }
    public string? Aciklama { get; set; }
}