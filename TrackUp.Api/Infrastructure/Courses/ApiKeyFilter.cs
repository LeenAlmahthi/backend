using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Infrastructure.Data;

namespace TrackUp.Api_.Infrastructure.Courses;

public sealed class ApiKeyFilter(TrackUpDataContext db, ApiKeyRateLimit rateLimit) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var supplied = context.HttpContext.Request.Headers["X-API-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(supplied)) { context.Result = new UnauthorizedResult(); return; }
        var prefix = supplied.Split('.', 2)[0];
        var key = await db.ApiKeys.AsNoTracking().FirstOrDefaultAsync(k => k.KeyPrefix == prefix && k.RevokedAt == null);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(supplied)));
        if (key is null || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(hash), Encoding.ASCII.GetBytes(key.KeyHash)))
        { context.Result = new UnauthorizedResult(); return; }
        if (!rateLimit.TryUse(key.Id, out var retryAfter))
        {
            context.HttpContext.Response.Headers["Retry-After"] = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
            context.Result = new ObjectResult(new { error = "Rate limit exceeded." }) { StatusCode = StatusCodes.Status429TooManyRequests };
            return;
        }
        context.HttpContext.Items["CourseApiKeyScope"] = key.AccessScope;
    }
}

// Per-process fixed window. Use shared expiring storage if the API is deployed with multiple instances.
public sealed class ApiKeyRateLimit
{
    private sealed class Window { public DateTimeOffset StartedAt; public int Count; }
    private readonly ConcurrentDictionary<Guid, Window> _windows = new();
    public bool TryUse(Guid id, out TimeSpan retryAfter)
    {
        var now = DateTimeOffset.UtcNow;
        var window = _windows.GetOrAdd(id, _ => new Window { StartedAt = now });
        lock (window)
        {
            if (now - window.StartedAt >= TimeSpan.FromMinutes(1)) { window.StartedAt = now; window.Count = 0; }
            retryAfter = TimeSpan.FromMinutes(1) - (now - window.StartedAt);
            if (window.Count >= 60) return false;
            window.Count++;
            return true;
        }
    }
}
