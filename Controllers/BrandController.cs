using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortalConfigAdmin.Data;

namespace PortalConfigAdmin.Controllers;

// The ONLY HTTP route the merchant portal consumes at runtime.
// Called on every visitor page load to resolve which brand to render.
[ApiController]
[Route("brand")]
public class BrandController : ControllerBase
{
    private readonly PortalConfigDbContext _db;

    public BrandController(PortalConfigDbContext db) { _db = db; }

    // GET /brand?host=fox.fundingplatform.co
    // GET /brand?slug=fox        (fallback for cases where host isn't available)
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? host, [FromQuery] string? slug)
    {
        if (string.IsNullOrWhiteSpace(host) && string.IsNullOrWhiteSpace(slug))
            return BadRequest(new { error = "host_or_slug_required" });

        var query = _db.FundingEntities.AsQueryable();

        if (!string.IsNullOrWhiteSpace(slug))
        {
            query = query.Where(e => e.Slug == slug);
        }
        else
        {
            // Match either primary hostname or an entry in the alt_hostnames JSON array.
            // JSON_CONTAINS is MySQL-native and avoids loading all rows for a string search.
            var hostJson = JsonSerializer.Serialize(host);
            query = query.Where(e =>
                e.PrimaryHostname == host ||
                EF.Functions.JsonContains(e.AltHostnamesJson, hostJson));
        }

        var brand = await query.FirstOrDefaultAsync();
        if (brand is null) return NotFound(new { error = "brand_not_found" });

        // Parse the JSON columns so the response is real JSON, not a JSON-in-a-string.
        return Ok(new
        {
            id = brand.Id,
            slug = brand.Slug,
            name = brand.Name,
            primaryHostname = brand.PrimaryHostname,
            altHostnames = ParseJsonArray(brand.AltHostnamesJson),
            theme = ParseJsonObject(brand.ThemeJson),
            supportEmail = brand.SupportEmail,
            supportPhone = brand.SupportPhone,
        });
    }

    private static JsonElement ParseJsonObject(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return ParseJsonObject("{}");
        return JsonDocument.Parse(json).RootElement.Clone();
    }

    private static JsonElement ParseJsonArray(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return ParseJsonObject("[]");
        return JsonDocument.Parse(json).RootElement.Clone();
    }
}
