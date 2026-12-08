using System.Security.Cryptography;
using System.Text;
using BookingApi.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace BookingApi.Infrastructure;

/// <summary>
/// Protects admin endpoints with a shared key in the X-Api-Key header.
/// Deliberately simple for a demo. A real multi-user system would use
/// proper authentication (e.g. JWT bearer tokens or Microsoft Entra ID).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AdminApiKeyAttribute : Attribute, IAuthorizationFilter
{
    public const string HeaderName = "X-Api-Key";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var configuredKey = context.HttpContext.RequestServices
            .GetRequiredService<IOptions<AdminOptions>>().Value.ApiKey;

        // No key configured means admin endpoints are switched off, rather than open.
        if (string.IsNullOrWhiteSpace(configuredKey) ||
            !context.HttpContext.Request.Headers.TryGetValue(HeaderName, out var providedKey) ||
            !KeysMatch(configuredKey, providedKey.ToString()))
        {
            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorised",
                Detail = $"A valid {HeaderName} header is required."
            })
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };
        }
    }

    // Constant-time comparison so the key can't be guessed from response timings.
    private static bool KeysMatch(string expected, string provided) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
            SHA256.HashData(Encoding.UTF8.GetBytes(provided)));
}
