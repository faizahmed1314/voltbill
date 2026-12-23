using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Routes and clusters come from appsettings.json. Cluster addresses use
// Aspire names like https+http://customers, resolved by service discovery.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

// Rate limiting at the edge (section 9).
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;

    // 100 requests a minute, shared by every route that uses this policy.
    o.AddFixedWindowLimiter("fixed", w =>
    {
        w.PermitLimit = 100;
        w.Window = TimeSpan.FromMinutes(1);
    });

    // And 20 requests every 10 seconds for each user (or IP address without a token),
    // so one noisy user cannot use up everyone's share.
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.User.Identity?.Name ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromSeconds(10) }));
});

// Check the token at the edge (section 10). YARP forwards the same
// Authorization header, and each service checks it again.
builder.Services.AddAuthentication()
    .AddKeycloakJwtBearer("keycloak", realm: "voltbill", o =>
    {
        o.TokenValidationParameters.ValidAudiences =
            ["customers-api", "metering-api", "billing-api", "payments-api"];
        o.MapInboundClaims = false;
        o.TokenValidationParameters.NameClaimType = "preferred_username";
        // Section 14: inside Docker Compose, Keycloak is plain HTTP on the private network.
        o.RequireHttpsMetadata = builder.Configuration.GetValue(
            "Keycloak:RequireHttpsMetadata", !builder.Environment.IsDevelopment());
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapReverseProxy();
app.MapDefaultEndpoints();

app.Run();
