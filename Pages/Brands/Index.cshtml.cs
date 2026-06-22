using System.Text.Json;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PortalConfigAdmin.Data;

namespace PortalConfigAdmin.Pages.Brands;

public class IndexModel : PageModel
{
    private readonly PortalConfigDbContext _db;

    public IndexModel(PortalConfigDbContext db) { _db = db; }

    public record BrandSummary(Guid Id, string Slug, string Name, string PrimaryHostname, string? PrimaryColor);

    public List<BrandSummary> Brands { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var rows = await _db.FundingEntities
            .OrderBy(e => e.Name)
            .Select(e => new
            {
                e.Id,
                e.Slug,
                e.Name,
                e.PrimaryHostname,
                e.ThemeJson,
            })
            .ToListAsync();

        Brands = rows.Select(r => new BrandSummary(
            r.Id, r.Slug, r.Name, r.PrimaryHostname,
            ExtractPrimaryColor(r.ThemeJson))).ToList();
    }

    // Pulls a swatch color out of the theme JSON for the list view.
    // Falls back through navy → blue → null so any reasonable theme renders.
    private static string? ExtractPrimaryColor(string themeJson)
    {
        if (string.IsNullOrWhiteSpace(themeJson)) return null;
        try
        {
            using var doc = JsonDocument.Parse(themeJson);
            foreach (var key in new[] { "navy", "blue", "primary" })
            {
                if (doc.RootElement.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String)
                    return v.GetString();
            }
        }
        catch (JsonException) { }
        return null;
    }
}
