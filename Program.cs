using System.Net.Http.Headers;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PortalConfigAdmin.Data;

var builder = WebApplication.CreateBuilder(args);

// Razor Pages for the admin UI; Controllers for the runtime /brand endpoint.
builder.Services.AddRazorPages();
builder.Services.AddControllers();

var connectionString = builder.Configuration.GetConnectionString("PortalConfigDb")
    ?? throw new InvalidOperationException(
        "Connection string 'PortalConfigDb' not set. " +
        "Add it to appsettings.json or env var ConnectionStrings__PortalConfigDb.");

builder.Services.AddDbContext<PortalConfigDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

// CORS: the merchant portal calls /brand from a different origin.
// Origins are read from configuration so prod can lock this down per-environment.
const string MerchantPortalCors = "MerchantPortal";
builder.Services.AddCors(opts =>
{
    opts.AddPolicy(MerchantPortalCors, p =>
    {
        var allowed = builder.Configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? Array.Empty<string>();
        p.WithOrigins(allowed).WithMethods("GET", "OPTIONS").AllowAnyHeader();
    });
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseCors(MerchantPortalCors);

// HTTP Basic auth in front of admin routes. The runtime /brand endpoint
// stays public (the merchant portal calls it before any user signs in and
// we don't want to put any creds in the public bundle). Admin Razor pages
// and static assets behind /css/* are gated by env-supplied creds —
// disabled when no user/password is configured so local dev works without
// a prompt.
var basicUser = builder.Configuration["BasicAuth:User"];
var basicPassword = builder.Configuration["BasicAuth:Password"];
if (!string.IsNullOrEmpty(basicUser) && !string.IsNullOrEmpty(basicPassword))
{
    var expected = "Basic " + Convert.ToBase64String(
        Encoding.UTF8.GetBytes($"{basicUser}:{basicPassword}"));
    app.Use(async (ctx, next) =>
    {
        // Allow the public runtime endpoint through without auth.
        if (ctx.Request.Path.StartsWithSegments("/brand"))
        {
            await next();
            return;
        }
        if (ctx.Request.Headers.TryGetValue("Authorization", out var got) && got == expected)
        {
            await next();
            return;
        }
        ctx.Response.Headers["WWW-Authenticate"] = "Basic realm=\"Portal Config\"";
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
    });
}

app.UseAuthorization();

app.MapRazorPages();
app.MapControllers();

app.Run();
