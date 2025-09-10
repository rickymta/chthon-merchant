using Microsoft.AspNetCore.Http;
using System.Net;

namespace ChthonPaymentGateway.Shared.Security.RateLimiting;

/// <summary>
/// Rate limiting service to protect APIs from abuse and ensure fair usage
/// Implements sliding window, fixed window, and token bucket algorithms
/// </summary>
public interface IRateLimitService
{
    Task<RateLimitResult> CheckRateLimitAsync(string clientId, string endpoint, RateLimitPolicy policy);
    Task ResetRateLimitAsync(string clientId, string endpoint);
    Task<RateLimitStatus> GetRateLimitStatusAsync(string clientId, string endpoint);
}

public class RateLimitService : IRateLimitService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<RateLimitService> _logger;
    private readonly TimeProvider _timeProvider;

    public RateLimitService(
        IDistributedCache cache, 
        ILogger<RateLimitService> logger,
        TimeProvider timeProvider)
    {
        _cache = cache;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public async Task<RateLimitResult> CheckRateLimitAsync(string clientId, string endpoint, RateLimitPolicy policy)
    {
        try
        {
            var key = GetRateLimitKey(clientId, endpoint);
            var now = _timeProvider.GetUtcNow();

            return policy.Algorithm switch
            {
                RateLimitAlgorithm.SlidingWindow => await CheckSlidingWindowAsync(key, policy, now),
                RateLimitAlgorithm.FixedWindow => await CheckFixedWindowAsync(key, policy, now),
                RateLimitAlgorithm.TokenBucket => await CheckTokenBucketAsync(key, policy, now),
                _ => new RateLimitResult { IsAllowed = false, ErrorMessage = "Unknown rate limit algorithm" }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking rate limit for client {ClientId} endpoint {Endpoint}", 
                             clientId, endpoint);
            
            // On error, allow the request to avoid blocking legitimate traffic
            return new RateLimitResult { IsAllowed = true, ErrorMessage = "Rate limit check failed" };
        }
    }

    public async Task ResetRateLimitAsync(string clientId, string endpoint)
    {
        try
        {
            var key = GetRateLimitKey(clientId, endpoint);
            await _cache.RemoveAsync(key);
            _logger.LogInformation("Rate limit reset for client {ClientId} endpoint {Endpoint}", clientId, endpoint);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reset rate limit for client {ClientId} endpoint {Endpoint}", 
                             clientId, endpoint);
        }
    }

    public async Task<RateLimitStatus> GetRateLimitStatusAsync(string clientId, string endpoint)
    {
        try
        {
            var key = GetRateLimitKey(clientId, endpoint);
            var cachedData = await _cache.GetStringAsync(key);
            
            if (cachedData == null)
            {
                return new RateLimitStatus
                {
                    RequestsRemaining = int.MaxValue,
                    ResetTime = DateTimeOffset.MaxValue
                };
            }

            var data = System.Text.Json.JsonSerializer.Deserialize<RateLimitData>(cachedData);
            return new RateLimitStatus
            {
                RequestsRemaining = Math.Max(0, data?.RemainingRequests ?? 0),
                ResetTime = data?.ResetTime ?? DateTimeOffset.MaxValue
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get rate limit status for client {ClientId} endpoint {Endpoint}", 
                             clientId, endpoint);
            
            return new RateLimitStatus
            {
                RequestsRemaining = 0,
                ResetTime = DateTimeOffset.UtcNow.AddMinutes(1)
            };
        }
    }

    private async Task<RateLimitResult> CheckSlidingWindowAsync(string key, RateLimitPolicy policy, DateTimeOffset now)
    {
        var windowKey = $"{key}:sliding";
        var requests = new List<long>();

        var cachedData = await _cache.GetStringAsync(windowKey);
        if (cachedData != null)
        {
            requests = System.Text.Json.JsonSerializer.Deserialize<List<long>>(cachedData) ?? new List<long>();
        }

        // Remove old requests outside the window
        var windowStart = now.AddSeconds(-policy.WindowSizeSeconds).ToUnixTimeSeconds();
        requests.RemoveAll(timestamp => timestamp < windowStart);

        if (requests.Count >= policy.MaxRequests)
        {
            var oldestRequest = DateTimeOffset.FromUnixTimeSeconds(requests.First());
            var retryAfter = oldestRequest.AddSeconds(policy.WindowSizeSeconds) - now;

            return new RateLimitResult
            {
                IsAllowed = false,
                RemainingRequests = 0,
                ResetTime = oldestRequest.AddSeconds(policy.WindowSizeSeconds),
                RetryAfter = retryAfter,
                ErrorMessage = "Rate limit exceeded"
            };
        }

        // Add current request
        requests.Add(now.ToUnixTimeSeconds());

        // Cache updated requests
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(policy.WindowSizeSeconds)
        };
        
        await _cache.SetStringAsync(windowKey, System.Text.Json.JsonSerializer.Serialize(requests), options);

        return new RateLimitResult
        {
            IsAllowed = true,
            RemainingRequests = policy.MaxRequests - requests.Count,
            ResetTime = now.AddSeconds(policy.WindowSizeSeconds)
        };
    }

    private async Task<RateLimitResult> CheckFixedWindowAsync(string key, RateLimitPolicy policy, DateTimeOffset now)
    {
        var windowStart = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, 
                                             now.Minute / (policy.WindowSizeSeconds / 60) * (policy.WindowSizeSeconds / 60), 
                                             0, now.Offset);
        var windowKey = $"{key}:fixed:{windowStart:yyyyMMddHHmmss}";

        var cachedData = await _cache.GetStringAsync(windowKey);
        var data = cachedData != null 
            ? System.Text.Json.JsonSerializer.Deserialize<RateLimitData>(cachedData) 
            : new RateLimitData { RequestCount = 0, ResetTime = windowStart.AddSeconds(policy.WindowSizeSeconds) };

        if (data.RequestCount >= policy.MaxRequests)
        {
            return new RateLimitResult
            {
                IsAllowed = false,
                RemainingRequests = 0,
                ResetTime = data.ResetTime,
                RetryAfter = data.ResetTime - now,
                ErrorMessage = "Rate limit exceeded"
            };
        }

        data.RequestCount++;
        data.RemainingRequests = policy.MaxRequests - data.RequestCount;

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpiration = data.ResetTime
        };

        await _cache.SetStringAsync(windowKey, System.Text.Json.JsonSerializer.Serialize(data), options);

        return new RateLimitResult
        {
            IsAllowed = true,
            RemainingRequests = data.RemainingRequests,
            ResetTime = data.ResetTime
        };
    }

    private async Task<RateLimitResult> CheckTokenBucketAsync(string key, RateLimitPolicy policy, DateTimeOffset now)
    {
        var bucketKey = $"{key}:bucket";
        var cachedData = await _cache.GetStringAsync(bucketKey);
        
        var bucket = cachedData != null 
            ? System.Text.Json.JsonSerializer.Deserialize<TokenBucket>(cachedData) 
            : new TokenBucket 
            { 
                Tokens = policy.MaxRequests, 
                LastRefill = now,
                MaxTokens = policy.MaxRequests,
                RefillRate = policy.MaxRequests / (double)policy.WindowSizeSeconds
            };

        // Refill tokens based on elapsed time
        var elapsed = (now - bucket.LastRefill).TotalSeconds;
        var tokensToAdd = elapsed * bucket.RefillRate;
        bucket.Tokens = Math.Min(bucket.MaxTokens, bucket.Tokens + tokensToAdd);
        bucket.LastRefill = now;

        if (bucket.Tokens < 1)
        {
            var timeToNextToken = TimeSpan.FromSeconds((1 - bucket.Tokens) / bucket.RefillRate);
            
            return new RateLimitResult
            {
                IsAllowed = false,
                RemainingRequests = 0,
                ResetTime = now.Add(timeToNextToken),
                RetryAfter = timeToNextToken,
                ErrorMessage = "Rate limit exceeded"
            };
        }

        bucket.Tokens -= 1;

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(policy.WindowSizeSeconds * 2)
        };

        await _cache.SetStringAsync(bucketKey, System.Text.Json.JsonSerializer.Serialize(bucket), options);

        return new RateLimitResult
        {
            IsAllowed = true,
            RemainingRequests = (int)Math.Floor(bucket.Tokens),
            ResetTime = now.AddSeconds(bucket.MaxTokens / bucket.RefillRate)
        };
    }

    private static string GetRateLimitKey(string clientId, string endpoint)
    {
        return $"ratelimit:{clientId}:{endpoint}";
    }
}

/// <summary>
/// Rate limiting middleware for ASP.NET Core applications
/// </summary>
public class RateLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IRateLimitService _rateLimitService;
    private readonly RateLimitOptions _options;
    private readonly ILogger<RateLimitMiddleware> _logger;

    public RateLimitMiddleware(
        RequestDelegate next,
        IRateLimitService rateLimitService,
        RateLimitOptions options,
        ILogger<RateLimitMiddleware> logger)
    {
        _next = next;
        _rateLimitService = rateLimitService;
        _options = options;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var clientId = GetClientIdentifier(context);
        var endpoint = GetEndpointIdentifier(context);
        var policy = GetApplicablePolicy(context);

        if (policy != null)
        {
            var result = await _rateLimitService.CheckRateLimitAsync(clientId, endpoint, policy);

            if (!result.IsAllowed)
            {
                await HandleRateLimitExceeded(context, result);
                return;
            }

            // Add rate limit headers to response
            AddRateLimitHeaders(context, result);
        }

        await _next(context);
    }

    private string GetClientIdentifier(HttpContext context)
    {
        // Try to get from API key first
        if (context.Request.Headers.TryGetValue("X-API-Key", out var apiKey))
        {
            return $"apikey:{apiKey.FirstOrDefault()}";
        }

        // Try to get from JWT token
        if (context.User?.Identity?.IsAuthenticated == true)
        {
            var userId = context.User.FindFirst("user_id")?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                return $"user:{userId}";
            }
        }

        // Fall back to IP address
        var clientIP = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return $"ip:{clientIP}";
    }

    private static string GetEndpointIdentifier(HttpContext context)
    {
        return $"{context.Request.Method}:{context.Request.Path}";
    }

    private RateLimitPolicy? GetApplicablePolicy(HttpContext context)
    {
        var endpoint = GetEndpointIdentifier(context);

        // Check for specific endpoint policies first
        foreach (var policy in _options.Policies.Where(p => p.Endpoints.Any()))
        {
            if (policy.Endpoints.Any(e => endpoint.StartsWith(e, StringComparison.OrdinalIgnoreCase)))
            {
                return policy;
            }
        }

        // Return default policy
        return _options.DefaultPolicy;
    }

    private async Task HandleRateLimitExceeded(HttpContext context, RateLimitResult result)
    {
        context.Response.StatusCode = (int)HttpStatusCode.TooManyRequests;
        
        if (result.RetryAfter.HasValue)
        {
            context.Response.Headers.Add("Retry-After", ((int)result.RetryAfter.Value.TotalSeconds).ToString());
        }

        var response = new
        {
            error = "Rate limit exceeded",
            message = result.ErrorMessage,
            retryAfter = result.RetryAfter?.TotalSeconds
        };

        await context.Response.WriteAsJsonAsync(response);

        _logger.LogWarning("Rate limit exceeded for client {ClientId} on endpoint {Endpoint}", 
                           GetClientIdentifier(context), GetEndpointIdentifier(context));
    }

    private static void AddRateLimitHeaders(HttpContext context, RateLimitResult result)
    {
        context.Response.Headers.Add("X-RateLimit-Limit", result.RemainingRequests.ToString());
        context.Response.Headers.Add("X-RateLimit-Remaining", result.RemainingRequests.ToString());
        
        if (result.ResetTime.HasValue)
        {
            context.Response.Headers.Add("X-RateLimit-Reset", result.ResetTime.Value.ToUnixTimeSeconds().ToString());
        }
    }
}

// Supporting classes and enums
public enum RateLimitAlgorithm
{
    SlidingWindow,
    FixedWindow,
    TokenBucket
}

public class RateLimitPolicy
{
    public string Name { get; set; } = string.Empty;
    public int MaxRequests { get; set; }
    public int WindowSizeSeconds { get; set; }
    public RateLimitAlgorithm Algorithm { get; set; } = RateLimitAlgorithm.SlidingWindow;
    public List<string> Endpoints { get; set; } = new();
}

public class RateLimitOptions
{
    public RateLimitPolicy? DefaultPolicy { get; set; }
    public List<RateLimitPolicy> Policies { get; set; } = new();
}

public class RateLimitResult
{
    public bool IsAllowed { get; set; }
    public int RemainingRequests { get; set; }
    public DateTimeOffset? ResetTime { get; set; }
    public TimeSpan? RetryAfter { get; set; }
    public string? ErrorMessage { get; set; }
}

public class RateLimitStatus
{
    public int RequestsRemaining { get; set; }
    public DateTimeOffset ResetTime { get; set; }
}

public class RateLimitData
{
    public int RequestCount { get; set; }
    public int RemainingRequests { get; set; }
    public DateTimeOffset ResetTime { get; set; }
}

public class TokenBucket
{
    public double Tokens { get; set; }
    public DateTimeOffset LastRefill { get; set; }
    public int MaxTokens { get; set; }
    public double RefillRate { get; set; }
}
