using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Security.Claims;

namespace ChthonPaymentGateway.Shared.Security.Middleware;

/// <summary>
/// Comprehensive security middleware that handles authentication, authorization, and security headers
/// Integrates JWT and API key authentication with role-based access control
/// </summary>
public class SecurityMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IApiKeyService _apiKeyService;
    private readonly ILogger<SecurityMiddleware> _logger;
    private readonly SecurityOptions _options;

    public SecurityMiddleware(
        RequestDelegate next,
        IJwtTokenService jwtTokenService,
        IApiKeyService apiKeyService,
        ILogger<SecurityMiddleware> logger,
        SecurityOptions options)
    {
        _next = next;
        _jwtTokenService = jwtTokenService;
        _apiKeyService = apiKeyService;
        _logger = logger;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Add security headers
        AddSecurityHeaders(context);

        // Check if endpoint requires authentication
        if (!RequiresAuthentication(context))
        {
            await _next(context);
            return;
        }

        // Try JWT authentication first, then API key
        var authResult = await TryJwtAuthentication(context) ?? await TryApiKeyAuthentication(context);

        if (authResult == null || !authResult.IsAuthenticated)
        {
            await HandleUnauthorized(context, authResult?.ErrorMessage ?? "Authentication required");
            return;
        }

        // Set user context
        context.User = authResult.Principal;

        // Check authorization
        if (!await CheckAuthorization(context, authResult))
        {
            await HandleForbidden(context, "Insufficient permissions");
            return;
        }

        await _next(context);
    }

    private async Task<AuthenticationResult?> TryJwtAuthentication(HttpContext context)
    {
        try
        {
            var token = ExtractJwtToken(context);
            if (string.IsNullOrEmpty(token))
            {
                return null;
            }

            var principal = await _jwtTokenService.ValidateTokenAsync(token);
            if (principal == null)
            {
                return new AuthenticationResult
                {
                    IsAuthenticated = false,
                    ErrorMessage = "Invalid or expired JWT token"
                };
            }

            return new AuthenticationResult
            {
                IsAuthenticated = true,
                Principal = principal,
                AuthenticationType = "JWT"
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "JWT authentication failed");
            return new AuthenticationResult
            {
                IsAuthenticated = false,
                ErrorMessage = "JWT authentication error"
            };
        }
    }

    private async Task<AuthenticationResult?> TryApiKeyAuthentication(HttpContext context)
    {
        try
        {
            var apiKey = ExtractApiKey(context);
            if (string.IsNullOrEmpty(apiKey))
            {
                return null;
            }

            var validationResult = await _apiKeyService.ValidateApiKeyAsync(apiKey);
            if (!validationResult.IsValid)
            {
                return new AuthenticationResult
                {
                    IsAuthenticated = false,
                    ErrorMessage = validationResult.ErrorMessage ?? "Invalid API key"
                };
            }

            // Create claims principal for API key
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, validationResult.MerchantId!),
                new("merchant_id", validationResult.MerchantId!),
                new("api_key_id", validationResult.ApiKey!.Id),
                new("auth_type", "ApiKey")
            };

            // Add permission claims
            var permissions = validationResult.Permissions!;
            if (permissions.CanReadOrders) claims.Add(new Claim("permission", "orders:read"));
            if (permissions.CanCreateOrders) claims.Add(new Claim("permission", "orders:create"));
            if (permissions.CanUpdateOrders) claims.Add(new Claim("permission", "orders:update"));
            if (permissions.CanProcessPayments) claims.Add(new Claim("permission", "payments:process"));
            if (permissions.CanRefundPayments) claims.Add(new Claim("permission", "payments:refund"));
            if (permissions.CanViewReports) claims.Add(new Claim("permission", "reports:view"));
            if (permissions.CanManageWebhooks) claims.Add(new Claim("permission", "webhooks:manage"));
            if (permissions.CanViewAnalytics) claims.Add(new Claim("permission", "analytics:view"));

            var identity = new ClaimsIdentity(claims, "ApiKey");
            var principal = new ClaimsPrincipal(identity);

            return new AuthenticationResult
            {
                IsAuthenticated = true,
                Principal = principal,
                AuthenticationType = "ApiKey",
                ApiKeyPermissions = permissions
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "API key authentication failed");
            return new AuthenticationResult
            {
                IsAuthenticated = false,
                ErrorMessage = "API key authentication error"
            };
        }
    }

    private async Task<bool> CheckAuthorization(HttpContext context, AuthenticationResult authResult)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint == null) return true;

        // Check if endpoint has authorization requirements
        var authorizeAttributes = endpoint.Metadata.GetOrderedMetadata<AuthorizeAttribute>();
        if (!authorizeAttributes.Any()) return true;

        foreach (var authorizeAttr in authorizeAttributes)
        {
            // Check roles
            if (!string.IsNullOrEmpty(authorizeAttr.Roles))
            {
                var requiredRoles = authorizeAttr.Roles.Split(',').Select(r => r.Trim());
                if (!requiredRoles.Any(role => context.User.IsInRole(role)))
                {
                    return false;
                }
            }

            // Check policy
            if (!string.IsNullOrEmpty(authorizeAttr.Policy))
            {
                var hasPermission = await CheckPolicy(context, authorizeAttr.Policy, authResult);
                if (!hasPermission) return false;
            }
        }

        return true;
    }

    private async Task<bool> CheckPolicy(HttpContext context, string policy, AuthenticationResult authResult)
    {
        // Handle custom policies based on the payment gateway requirements
        return policy switch
        {
            "CanProcessPayments" => CheckPermission(context, "payments:process"),
            "CanRefundPayments" => CheckPermission(context, "payments:refund"),
            "CanCreateOrders" => CheckPermission(context, "orders:create"),
            "CanViewReports" => CheckPermission(context, "reports:view"),
            "CanManageWebhooks" => CheckPermission(context, "webhooks:manage"),
            "MerchantOwnership" => await CheckMerchantOwnership(context, authResult),
            _ => false
        };
    }

    private static bool CheckPermission(HttpContext context, string permission)
    {
        return context.User.HasClaim("permission", permission);
    }

    private async Task<bool> CheckMerchantOwnership(HttpContext context, AuthenticationResult authResult)
    {
        // Check if the authenticated user/API key belongs to the merchant in the request
        var merchantIdFromAuth = context.User.FindFirst("merchant_id")?.Value;
        if (string.IsNullOrEmpty(merchantIdFromAuth)) return false;

        // Extract merchant ID from route or query parameters
        var merchantIdFromRoute = context.Request.RouteValues["merchantId"]?.ToString() ??
                                  context.Request.Query["merchantId"].FirstOrDefault();

        if (string.IsNullOrEmpty(merchantIdFromRoute)) return true; // No merchant restriction in route

        return string.Equals(merchantIdFromAuth, merchantIdFromRoute, StringComparison.OrdinalIgnoreCase);
    }

    private static bool RequiresAuthentication(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint == null) return false;

        // Check for AllowAnonymous attribute
        if (endpoint.Metadata.GetMetadata<AllowAnonymousAttribute>() != null)
        {
            return false;
        }

        // Check for Authorize attribute
        return endpoint.Metadata.GetMetadata<AuthorizeAttribute>() != null;
    }

    private static string? ExtractJwtToken(HttpContext context)
    {
        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
        if (authHeader != null && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return authHeader.Substring(7);
        }
        return null;
    }

    private static string? ExtractApiKey(HttpContext context)
    {
        // Try X-API-Key header first
        if (context.Request.Headers.TryGetValue("X-API-Key", out var headerValue))
        {
            return headerValue.FirstOrDefault();
        }

        // Try query parameter
        if (context.Request.Query.TryGetValue("api_key", out var queryValue))
        {
            return queryValue.FirstOrDefault();
        }

        return null;
    }

    private void AddSecurityHeaders(HttpContext context)
    {
        var response = context.Response;

        if (_options.AddSecurityHeaders)
        {
            // HSTS (HTTP Strict Transport Security)
            if (!response.Headers.ContainsKey("Strict-Transport-Security"))
            {
                response.Headers.Add("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
            }

            // Content Security Policy
            if (!response.Headers.ContainsKey("Content-Security-Policy"))
            {
                response.Headers.Add("Content-Security-Policy", 
                    "default-src 'self'; script-src 'self'; object-src 'none'; frame-ancestors 'none'");
            }

            // X-Frame-Options
            if (!response.Headers.ContainsKey("X-Frame-Options"))
            {
                response.Headers.Add("X-Frame-Options", "DENY");
            }

            // X-Content-Type-Options
            if (!response.Headers.ContainsKey("X-Content-Type-Options"))
            {
                response.Headers.Add("X-Content-Type-Options", "nosniff");
            }

            // Referrer-Policy
            if (!response.Headers.ContainsKey("Referrer-Policy"))
            {
                response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");
            }

            // Permissions-Policy
            if (!response.Headers.ContainsKey("Permissions-Policy"))
            {
                response.Headers.Add("Permissions-Policy", 
                    "geolocation=(), microphone=(), camera=()");
            }
        }

        // Remove server header for security
        response.Headers.Remove("Server");
    }

    private async Task HandleUnauthorized(HttpContext context, string message)
    {
        context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
        
        var response = new
        {
            error = "Unauthorized",
            message = message,
            timestamp = DateTimeOffset.UtcNow
        };

        await context.Response.WriteAsJsonAsync(response);
    }

    private async Task HandleForbidden(HttpContext context, string message)
    {
        context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
        
        var response = new
        {
            error = "Forbidden", 
            message = message,
            timestamp = DateTimeOffset.UtcNow
        };

        await context.Response.WriteAsJsonAsync(response);
    }
}

/// <summary>
/// Authentication result containing user principal and authentication details
/// </summary>
public class AuthenticationResult
{
    public bool IsAuthenticated { get; set; }
    public ClaimsPrincipal? Principal { get; set; }
    public string? AuthenticationType { get; set; }
    public string? ErrorMessage { get; set; }
    public ApiKeyPermissions? ApiKeyPermissions { get; set; }
}

/// <summary>
/// Security middleware configuration options
/// </summary>
public class SecurityOptions
{
    public bool AddSecurityHeaders { get; set; } = true;
    public bool RequireHttps { get; set; } = true;
    public List<string> AllowedOrigins { get; set; } = new();
    public List<string> BypassAuthenticationPaths { get; set; } = new();
}

/// <summary>
/// Extension methods for security middleware registration
/// </summary>
public static class SecurityMiddlewareExtensions
{
    public static IApplicationBuilder UseSecurityMiddleware(this IApplicationBuilder builder, SecurityOptions? options = null)
    {
        return builder.UseMiddleware<SecurityMiddleware>(options ?? new SecurityOptions());
    }

    public static IServiceCollection AddPaymentGatewaySecurity(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure JWT settings
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() 
                         ?? throw new InvalidOperationException("JWT settings not found in configuration");
        services.AddSingleton(jwtSettings);

        // Configure security options
        var securityOptions = configuration.GetSection("SecurityOptions").Get<SecurityOptions>() ?? new SecurityOptions();
        services.AddSingleton(securityOptions);

        // Register security services
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<ITokenBlacklistService, TokenBlacklistService>();
        services.AddScoped<IApiKeyService, ApiKeyService>();

        // Configure JWT authentication
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                    System.Text.Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(5)
            };
        });

        // Configure authorization
        services.AddAuthorization(options =>
        {
            options.AddPolicy("CanProcessPayments", policy => 
                policy.RequireClaim("permission", "payments:process"));
            options.AddPolicy("CanRefundPayments", policy => 
                policy.RequireClaim("permission", "payments:refund"));
            options.AddPolicy("CanCreateOrders", policy => 
                policy.RequireClaim("permission", "orders:create"));
            options.AddPolicy("CanViewReports", policy => 
                policy.RequireClaim("permission", "reports:view"));
            options.AddPolicy("CanManageWebhooks", policy => 
                policy.RequireClaim("permission", "webhooks:manage"));
            options.AddPolicy("MerchantOwnership", policy =>
                policy.RequireAssertion(context => true)); // Handled in middleware
        });

        return services;
    }
}
