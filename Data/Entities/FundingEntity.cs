using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PortalConfigAdmin.Data.Entities;

// One row per brand the merchant portal can serve. The portal calls
// GET /brand?host=<hostname> at page load; the response below is what
// gets serialized.
[Table("funding_entities")]
public class FundingEntity
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    // Stable public identifier (e.g. "fox", "redwood"). Never displayed
    // to merchants; used internally + sent as X-Funding-Entity header
    // by the merchant portal on calls to the external production server.
    [Required, MaxLength(64)]
    [Column("slug")]
    public string Slug { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    // Primary hostname that resolves to this brand. Unique across the table.
    [Required, MaxLength(255)]
    [Column("primary_hostname")]
    public string PrimaryHostname { get; set; } = string.Empty;

    // Additional hostnames that should resolve to this brand (dev/staging
    // aliases, vanity URLs, etc.). Stored as a JSON array of strings.
    [Column("alt_hostnames", TypeName = "json")]
    public string AltHostnamesJson { get; set; } = "[]";

    // The full theme object — colors, logo URL, login copy, login stats.
    // Stored as JSON so adding/removing visual tokens doesn't require a
    // schema migration. The merchant portal reads whatever keys it knows
    // about and ignores the rest.
    [Column("theme", TypeName = "json")]
    public string ThemeJson { get; set; } = "{}";

    [MaxLength(255)]
    [Column("support_email")]
    public string? SupportEmail { get; set; }

    [MaxLength(64)]
    [Column("support_phone")]
    public string? SupportPhone { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
