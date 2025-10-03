
namespace CariTakip.WebApi.Services;

public interface ISecurityService
{
    bool IsValidInput(string input);
    string SanitizeInput(string input);
    bool IsAllowedFileType(string fileName);
    bool IsValidGuid(string input);
    Task<bool> CheckRateLimitAsync(string key, int maxRequests, TimeSpan window);
}
