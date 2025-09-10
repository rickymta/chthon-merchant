using ChthonPaymentGateway.Shared.Security.Authentication;
using ChthonPaymentGateway.Shared.Security.Data;
using ChthonPaymentGateway.Shared.Security.Middleware;
using ChthonPaymentGateway.Shared.Security.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ChthonPaymentGateway.Shared.Security;

/// <summary>
/// Main security configuration and registration for the payment gateway
/// Provides comprehensive security setup including authentication, authorization, and rate limiting
/// </summary>
public static class SecurityConfiguration
{
    /// <summary>
    /// Configure all security services for the payment gateway
    /// </summary>
    public static IServiceCollection AddPaymentGatewaySecurity(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Get connection strings
        var connectionString = configuration.GetConnectionString("DefaultConnection") 
                              ?? throw new InvalidOperationException("Database connection string not found");

        // Configure security data layer
        services.AddSecurityData(connectionString);

        // Configure JWT settings
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() 
                         ?? throw new InvalidOperationException("JWT settings not found in configuration");
        services.AddSingleton(jwtSettings);

        // Configure security options
        var securityOptions = configuration.GetSection("SecurityOptions").Get<SecurityOptions>() ?? new SecurityOptions();
        services.AddSingleton(securityOptions);

        // Configure rate limiting
        var rateLimitOptions = configuration.GetSection("RateLimitOptions").Get<RateLimitOptions>() ?? new RateLimitOptions
        {
            DefaultPolicy = new RateLimitPolicy
            {
                Name = "Default",
                MaxRequests = 100,
                WindowSizeSeconds = 60,
                Algorithm = RateLimitAlgorithm.SlidingWindow
            },
            Policies = new List<RateLimitPolicy>
            {
                new()
                {
                    Name = "Auth",
                    MaxRequests = 10,
                    WindowSizeSeconds = 60,
                    Algorithm = RateLimitAlgorithm.FixedWindow,
                    Endpoints = new List<string> { "POST:/api/auth/login", "POST:/api/auth/refresh" }
                },
                new()
                {
                    Name = "Payments",
                    MaxRequests = 50,
                    WindowSizeSeconds = 60,
                    Algorithm = RateLimitAlgorithm.TokenBucket,
                    Endpoints = new List<string> { "POST:/api/payments/process", "POST:/api/payments/refund" }
                },
                new()
                {
                    Name = "Orders",
                    MaxRequests = 200,
                    WindowSizeSeconds = 60,
                    Algorithm = RateLimitAlgorithm.SlidingWindow,
                    Endpoints = new List<string> { "GET:/api/orders", "POST:/api/orders" }
                }
            }
        };
        services.AddSingleton(rateLimitOptions);

        // Register security services
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<ITokenBlacklistService, TokenBlacklistService>();
        services.AddScoped<IApiKeyService, ApiKeyService>();
        services.AddScoped<IRateLimitService, RateLimitService>();

        // Configure authentication and authorization
        services.AddPaymentGatewayAuthentication(jwtSettings);
        services.AddPaymentGatewayAuthorization();

        return services;
    }

    /// <summary>
    /// Configure the security pipeline for the payment gateway application
    /// </summary>
    public static IApplicationBuilder UsePaymentGatewaySecurity(
        this IApplicationBuilder app,
        SecurityOptions? securityOptions = null,
        RateLimitOptions? rateLimitOptions = null)
    {
        // Use HTTPS redirection
        app.UseHttpsRedirection();

        // Add security headers and authentication middleware
        app.UseSecurityMiddleware(securityOptions);

        // Add rate limiting middleware
        app.UseRateLimiting(rateLimitOptions);

        // Add CORS (should be configured based on your requirements)
        app.UseCors(policy =>
        {
            policy.WithOrigins(securityOptions?.AllowedOrigins.ToArray() ?? Array.Empty<string>())
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        });

        // Add authentication and authorization
        app.UseAuthentication();
        app.UseAuthorization();

        return app;
    }

    private static IServiceCollection AddPaymentGatewayAuthentication(
        this IServiceCollection services, 
        JwtSettings jwtSettings)
    {
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = "MultiScheme";
            options.DefaultChallengeScheme = "MultiScheme";
        })
        .AddPolicyScheme("MultiScheme", "JWT or API Key", options =>
        {
            options.ForwardDefaultSelector = context =>
            {
                var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
                if (authHeader?.StartsWith("Bearer ") == true)
                {
                    return "JWT";
                }
                
                var apiKey = context.Request.Headers["X-API-Key"].FirstOrDefault() ??
                            context.Request.Query["api_key"].FirstOrDefault();
                if (!string.IsNullOrEmpty(apiKey))
                {
                    return "ApiKey";
                }

                return "JWT"; // Default to JWT
            };
        })
        .AddJwtBearer("JWT", options =>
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
                ClockSkew = TimeSpan.FromMinutes(5),
                RequireExpirationTime = true,
                RequireSignedTokens = true
            };

            options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
            {
                OnAuthenticationFailed = context =>
                {
                    var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<SecurityConfiguration>>();
                    logger.LogWarning("JWT authentication failed: {Error}", context.Exception.Message);
                    return Task.CompletedTask;
                },
                OnTokenValidated = context =>
                {
                    var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<SecurityConfiguration>>();
                    var userId = context.Principal?.FindFirst("user_id")?.Value;
                    logger.LogDebug("JWT token validated for user {UserId}", userId);
                    return Task.CompletedTask;
                }
            };
        })
        .AddScheme<ApiKeyAuthenticationSchemeOptions, ApiKeyAuthenticationHandler>("ApiKey", options => { });

        return services;
    }

    private static IServiceCollection AddPaymentGatewayAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            // Permission-based policies
            options.AddPolicy("CanProcessPayments", policy => 
                policy.RequireAssertion(context =>
                    context.User.HasClaim("permission", "payments:process") ||
                    context.User.IsInRole("Admin")));

            options.AddPolicy("CanRefundPayments", policy => 
                policy.RequireAssertion(context =>
                    context.User.HasClaim("permission", "payments:refund") ||
                    context.User.IsInRole("Admin")));

            options.AddPolicy("CanCreateOrders", policy => 
                policy.RequireAssertion(context =>
                    context.User.HasClaim("permission", "orders:create") ||
                    context.User.IsInRole("Admin")));

            options.AddPolicy("CanViewReports", policy => 
                policy.RequireAssertion(context =>
                    context.User.HasClaim("permission", "reports:view") ||
                    context.User.IsInRole("Admin")));

            options.AddPolicy("CanManageWebhooks", policy => 
                policy.RequireAssertion(context =>
                    context.User.HasClaim("permission", "webhooks:manage") ||
                    context.User.IsInRole("Admin")));

            // Merchant ownership policy
            options.AddPolicy("MerchantOwnership", policy =>
                policy.RequireAssertion(context =>
                {
                    var merchantIdFromAuth = context.User.FindFirst("merchant_id")?.Value;
                    if (string.IsNullOrEmpty(merchantIdFromAuth)) return false;

                    // Get merchant ID from route or query
                    var httpContext = context.Resource as Microsoft.AspNetCore.Http.HttpContext;
                    var merchantIdFromRoute = httpContext?.Request.RouteValues["merchantId"]?.ToString() ??
                                              httpContext?.Request.Query["merchantId"].FirstOrDefault();

                    if (string.IsNullOrEmpty(merchantIdFromRoute)) return true; // No merchant restriction

                    return string.Equals(merchantIdFromAuth, merchantIdFromRoute, StringComparison.OrdinalIgnoreCase);
                }));

            // Admin policy
            options.AddPolicy("RequireAdmin", policy =>
                policy.RequireRole("Admin"));

            // API key specific policies
            options.AddPolicy("RequireApiKey", policy =>
                policy.RequireAssertion(context =>
                    context.User.HasClaim("auth_type", "ApiKey")));
        });

        return services;
    }

    public static IApplicationBuilder UseRateLimiting(this IApplicationBuilder builder, RateLimitOptions? options = null)
    {
        return builder.UseMiddleware<RateLimitMiddleware>(options ?? new RateLimitOptions());
    }
}

/// <summary>
/// API Key authentication scheme options
/// </summary>
public class ApiKeyAuthenticationSchemeOptions : Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions
{
    public const string DefaultScheme = "ApiKey";
    public string Scheme => DefaultScheme;
    public string AuthenticationType => DefaultScheme;
}

/// <summary>
/// API Key authentication handler
/// </summary>
public class ApiKeyAuthenticationHandler : Microsoft.AspNetCore.Authentication.AuthenticationHandler<ApiKeyAuthenticationSchemeOptions>
{
    private readonly IApiKeyService _apiKeyService;

    public ApiKeyAuthenticationHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<ApiKeyAuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder,
        IApiKeyService apiKeyService) : base(options, logger, encoder)
    {
        _apiKeyService = apiKeyService;
    }

    protected override async Task<Microsoft.AspNetCore.Authentication.AuthenticateResult> HandleAuthenticateAsync()
    {
        var apiKey = Request.Headers["X-API-Key"].FirstOrDefault() ??
                     Request.Query["api_key"].FirstOrDefault();

        if (string.IsNullOrEmpty(apiKey))
        {
            return Microsoft.AspNetCore.Authentication.AuthenticateResult.NoResult();
        }

        var validationResult = await _apiKeyService.ValidateApiKeyAsync(apiKey);
        if (!validationResult.IsValid)
        {
            return Microsoft.AspNetCore.Authentication.AuthenticateResult.Fail("Invalid API key");
        }

        var claims = new List<System.Security.Claims.Claim>
        {
            new(System.Security.Claims.ClaimTypes.NameIdentifier, validationResult.MerchantId!),
            new("merchant_id", validationResult.MerchantId!),
            new("api_key_id", validationResult.ApiKey!.Id),
            new("auth_type", "ApiKey")
        };

        // Add permission claims
        var permissions = validationResult.Permissions!;
        if (permissions.CanReadOrders) claims.Add(new System.Security.Claims.Claim("permission", "orders:read"));
        if (permissions.CanCreateOrders) claims.Add(new System.Security.Claims.Claim("permission", "orders:create"));
        if (permissions.CanUpdateOrders) claims.Add(new System.Security.Claims.Claim("permission", "orders:update"));
        if (permissions.CanProcessPayments) claims.Add(new System.Security.Claims.Claim("permission", "payments:process"));
        if (permissions.CanRefundPayments) claims.Add(new System.Security.Claims.Claim("permission", "payments:refund"));
        if (permissions.CanViewReports) claims.Add(new System.Security.Claims.Claim("permission", "reports:view"));
        if (permissions.CanManageWebhooks) claims.Add(new System.Security.Claims.Claim("permission", "webhooks:manage"));
        if (permissions.CanViewAnalytics) claims.Add(new System.Security.Claims.Claim("permission", "analytics:view"));

        var identity = new System.Security.Claims.ClaimsIdentity(claims, Scheme.Name);
        var principal = new System.Security.Claims.ClaimsPrincipal(identity);
        var ticket = new Microsoft.AspNetCore.Authentication.AuthenticationTicket(principal, Scheme.Name);

        return Microsoft.AspNetCore.Authentication.AuthenticateResult.Success(ticket);
    }
}
