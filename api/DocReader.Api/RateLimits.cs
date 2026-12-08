using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace DocReader.Api;

public static class RateLimits
{
    public const string Upload = "upload";

    // Each signed in user gets their own bucket, so one busy user cannot block the others.
    // Uploads cost money (model calls), which is why this endpoint is limited.
    public static void AddUploadLimit(this RateLimiterOptions options, int uploadsPerMinute)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        options.AddPolicy(Upload, http =>
        {
            string key = http.User.Identity?.Name
                ?? http.Connection.RemoteIpAddress?.ToString()
                ?? "anonymous";

            return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = uploadsPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
        });
    }
}
