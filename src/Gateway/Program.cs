using Microsoft.AspNetCore.RateLimiting;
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

    // And 20 requests every 10 seconds for each IP address,
    // so one noisy client cannot use up everyone's share.
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromSeconds(10) }));
});

var app = builder.Build();

app.UseRateLimiter();

app.MapReverseProxy();
app.MapDefaultEndpoints();

app.Run();
