namespace PartnerPortal.Domain.Entities;

public enum UserRole { Admin, Partner }

public sealed class User : AuditableEntity
{
    public string Login { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Partner;
    public int? PartnerId { get; set; }
    public Partner? Partner { get; set; }
    public bool IsActive { get; set; } = true;
    public int SessionVersion { get; set; }
}
