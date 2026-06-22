using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PortalConfigAdmin.Data;

namespace PortalConfigAdmin.Pages.Brands;

public class EditModel : PageModel
{
    private readonly PortalConfigDbContext _db;
    private readonly string _portalAssetBaseUrl;

    public EditModel(PortalConfigDbContext db, IConfiguration config)
    {
        _db = db;
        _portalAssetBaseUrl = (config["PortalAssetBaseUrl"] ?? "").TrimEnd('/');
    }

    // Resolves a (possibly relative) asset URL to an absolute one for preview
    // rendering. Relative paths starting with `/` get prefixed with the
    // configured portal origin so the admin's <img> tags can actually load
    // assets that live on the portal domain (or, in prod, on GCS).
    public string ResolveAssetUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "";
        if (url.StartsWith("http://") || url.StartsWith("https://")) return url;
        if (url.StartsWith("/") && _portalAssetBaseUrl.Length > 0) return _portalAssetBaseUrl + url;
        return url;
    }

    // Bound form. Theme values are flattened so model binding works cleanly with
    // standard form posts (no client-side JS required).
    public class BrandForm
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = "";
        public string PrimaryHostname { get; set; } = "";
        public string AltHostnamesText { get; set; } = "";

        public string? LogoUrl { get; set; }
        public string? LogoUrlOnDark { get; set; }
        public bool LogoOnDark { get; set; }
        public string? FaviconUrl { get; set; }

        // Theme color keys → hex (or rgba). Names match the merchant portal's
        // CSS variable mapping (--portal-navy, --portal-blue, etc.).
        public Dictionary<string, string?> Colors { get; set; } = new();

        public string? LoginEyebrow { get; set; }
        public string? LoginHeadline { get; set; }
        public string? LoginTagline { get; set; }

        public List<string> StatLabels { get; set; } = new() { "", "", "" };
        public List<string> StatValues { get; set; } = new() { "", "", "" };

        public string? SupportEmail { get; set; }
        public string? SupportPhone { get; set; }
    }

    public record ColorField(string Key, string Label, string? CurrentValue);

    // The set of color keys we expose in the UI. Matches the keys read by the
    // merchant portal's BrandProvider — adding more here = more colors editable
    // without changing portal code.
    public static readonly (string Key, string Label)[] ThemeColorKeys = new[]
    {
        ("navy", "Navy (primary)"),
        ("navyDeep", "Navy deep (gradient end)"),
        ("blue", "Blue (accent)"),
        ("blueMid", "Blue mid"),
        ("blueLight", "Blue light"),
        ("blueFaint", "Blue faint"),
    };

    [BindProperty] public BrandForm Form { get; set; } = new();

    public string Slug { get; private set; } = "";
    public string? PrimaryColor { get; private set; }
    public JsonElement Theme { get; private set; }
    public List<ColorField> ColorFields { get; private set; } = new();
    public bool JustSaved { get; private set; }
    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, [FromQuery] bool saved = false)
    {
        var brand = await _db.FundingEntities.FirstOrDefaultAsync(e => e.Id == id);
        if (brand is null) return NotFound();

        Slug = brand.Slug;
        JustSaved = saved;
        Theme = ParseJsonObject(brand.ThemeJson);

        Form = new BrandForm
        {
            Id = brand.Id,
            Name = brand.Name,
            PrimaryHostname = brand.PrimaryHostname,
            AltHostnamesText = string.Join(", ", ParseStringArray(brand.AltHostnamesJson)),
            LogoUrl = ReadString(Theme, "logoUrl"),
            LogoUrlOnDark = ReadString(Theme, "logoUrlOnDark"),
            LogoOnDark = ReadBool(Theme, "logoOnDark"),
            FaviconUrl = ReadString(Theme, "faviconUrl"),
            LoginEyebrow = ReadString(Theme, "loginEyebrow"),
            LoginHeadline = ReadString(Theme, "loginHeadline"),
            LoginTagline = ReadString(Theme, "loginTagline"),
            SupportEmail = brand.SupportEmail,
            SupportPhone = brand.SupportPhone,
            Colors = ThemeColorKeys.ToDictionary(k => k.Key, k => ReadString(Theme, k.Key)),
        };

        ReadStats(Theme, Form.StatLabels, Form.StatValues);
        BuildView(brand);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var brand = await _db.FundingEntities.FirstOrDefaultAsync(e => e.Id == Form.Id);
        if (brand is null) return NotFound();

        // Build the new theme JSON: start from existing (preserve unknown keys),
        // overwrite the fields the form owns.
        var theme = ParseToDictionary(brand.ThemeJson);

        SetOrRemove(theme, "logoUrl", Form.LogoUrl);
        SetOrRemove(theme, "logoUrlOnDark", Form.LogoUrlOnDark);
        theme["logoOnDark"] = Form.LogoOnDark;
        SetOrRemove(theme, "faviconUrl", Form.FaviconUrl);

        foreach (var (key, _) in ThemeColorKeys)
        {
            Form.Colors.TryGetValue(key, out var value);
            SetOrRemove(theme, key, value);
        }

        SetOrRemove(theme, "loginEyebrow", Form.LoginEyebrow);
        SetOrRemove(theme, "loginHeadline", Form.LoginHeadline);
        SetOrRemove(theme, "loginTagline", Form.LoginTagline);

        var stats = new List<object>();
        for (int i = 0; i < 3; i++)
        {
            var label = Form.StatLabels.ElementAtOrDefault(i) ?? "";
            var value = Form.StatValues.ElementAtOrDefault(i) ?? "";
            if (!string.IsNullOrWhiteSpace(label) || !string.IsNullOrWhiteSpace(value))
                stats.Add(new { label, value });
        }
        if (stats.Count > 0) theme["loginStats"] = stats;
        else theme.Remove("loginStats");

        brand.Name = Form.Name;
        brand.PrimaryHostname = Form.PrimaryHostname;
        brand.AltHostnamesJson = JsonSerializer.Serialize(
            Form.AltHostnamesText
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .ToArray());
        brand.ThemeJson = JsonSerializer.Serialize(theme);
        brand.SupportEmail = string.IsNullOrWhiteSpace(Form.SupportEmail) ? null : Form.SupportEmail;
        brand.SupportPhone = string.IsNullOrWhiteSpace(Form.SupportPhone) ? null : Form.SupportPhone;
        brand.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ErrorMessage = $"Save failed: {ex.InnerException?.Message ?? ex.Message}";
            BuildView(brand);
            return Page();
        }

        return RedirectToPage(new { id = brand.Id, saved = true });
    }

    private void BuildView(Data.Entities.FundingEntity brand)
    {
        Slug = brand.Slug;
        Theme = ParseJsonObject(brand.ThemeJson);
        PrimaryColor = ReadString(Theme, "navy") ?? ReadString(Theme, "blue");
        ColorFields = ThemeColorKeys
            .Select(k => new ColorField(k.Key, k.Label, Form.Colors.GetValueOrDefault(k.Key) ?? ReadString(Theme, k.Key)))
            .ToList();
    }

    private static JsonElement ParseJsonObject(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) json = "{}";
        return JsonDocument.Parse(json).RootElement.Clone();
    }

    private static Dictionary<string, object?> ParseToDictionary(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        var dict = JsonSerializer.Deserialize<Dictionary<string, object?>>(json);
        return dict ?? new();
    }

    private static string?[] ParseStringArray(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<string?>();
        try { return JsonSerializer.Deserialize<string?[]>(json) ?? Array.Empty<string?>(); }
        catch (JsonException) { return Array.Empty<string?>(); }
    }

    private static string? ReadString(JsonElement obj, string key) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() : null;

    private static bool ReadBool(JsonElement obj, string key) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False
            && v.GetBoolean();

    private static void ReadStats(JsonElement obj, List<string> labels, List<string> values)
    {
        if (obj.ValueKind != JsonValueKind.Object) return;
        if (!obj.TryGetProperty("loginStats", out var stats) || stats.ValueKind != JsonValueKind.Array) return;

        for (int i = 0; i < Math.Min(3, stats.GetArrayLength()); i++)
        {
            var stat = stats[i];
            if (stat.ValueKind != JsonValueKind.Object) continue;
            labels[i] = ReadString(stat, "label") ?? "";
            values[i] = ReadString(stat, "value") ?? "";
        }
    }

    private static void SetOrRemove(Dictionary<string, object?> dict, string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) dict.Remove(key);
        else dict[key] = value;
    }
}
