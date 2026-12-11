// API host (companies = tenants): wires Serilog, infrastructure, every module, auth, rate limiting, localization,
// SignalR, problem details, /health and the development seeder.
using System.Text;
using System.Threading.RateLimiting;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using PosSaas.Api;
using PosSaas.Api.Hubs;
using PosSaas.Api.Errors;
using PosSaas.Api.Health;
using PosSaas.Api.Localization;
using PosSaas.Api.Middleware;
using PosSaas.Api.Seeding;
using PosSaas.Infrastructure;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Infrastructure.Security;
using PosSaas.SharedKernel.Security;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// Serilog replaces the default logger; sinks and levels come from the "Serilog" configuration section.
builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddInfrastructure(configuration);

var modules = ModuleCatalog.All();
foreach (var module in modules)
{
    module.AddServices(builder.Services, configuration);
}

var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt configuration section is missing.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ClockSkew = TimeSpan.FromMinutes(1),
        };
        // Browsers cannot set headers on WebSocket requests, so SignalR sends the token in the query string.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = token;
                }
                return Task.CompletedTask;
            },
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthPolicies.CompanySelected, policy => policy.RequireAuthenticatedUser().RequireClaim(AppClaimTypes.CompanyId));
    options.AddPolicy(AuthPolicies.PlatformAdmin, policy => policy.RequireAuthenticatedUser().RequireClaim(AppClaimTypes.PlatformAdmin, "true"));
});

// Spec 9: rate-limited login. Fixed window per client IP for signup, login, refresh and PIN login.
var authLimit = configuration.GetSection("RateLimiting:Auth");
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy(RateLimitPolicies.Auth, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = authLimit.GetValue("PermitLimit", 10),
            Window = TimeSpan.FromSeconds(authLimit.GetValue("WindowSeconds", 60)),
            QueueLimit = 0,
        }));
    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
        await context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context.HttpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Extensions = { ["code"] = "rate_limit.exceeded" },
            },
        });
    };
});
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsDefaults.Enrich);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database", tags: ["ready"]);
builder.Services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));
builder.Services.AddSingleton<DevDataSeeder>();
builder.Services.AddSingleton<PosSaas.SharedKernel.Localization.IMessageLocalizer, PosSaas.Api.Localization.MessageLocalizer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Accept-Language picks English or Arabic for error messages (spec 5.13).
app.UseRequestLocalization(options => options
    .AddSupportedCultures(ErrorLocalizer.SupportedCultures)
    .AddSupportedUICultures(ErrorLocalizer.SupportedCultures)
    .SetDefaultCulture("en"));
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();

foreach (var module in modules)
{
    module.MapEndpoints(app);
}

app.MapHub<LiveHub>("/hubs/live");
app.MapHealthChecks("/health", new() { ResponseWriter = HealthResponseWriter.WriteAsync }).AllowAnonymous();

var seed = configuration.GetSection(SeedOptions.SectionName).Get<SeedOptions>() ?? new SeedOptions();
if (seed.Enabled)
{
    await app.Services.GetRequiredService<DevDataSeeder>().SeedAsync(seed);
}

app.Run();

// Exposed for integration tests.
public partial class Program;
