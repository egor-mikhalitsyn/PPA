namespace PartnerPortal.Domain.Entities;

// Tokens are encrypted by Infrastructure. Never use this entity as an API response.
public sealed class AmoCrmToken : IOrganizationEntity
{
    public int OrganizationId { get; set; }
    public int Id { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
