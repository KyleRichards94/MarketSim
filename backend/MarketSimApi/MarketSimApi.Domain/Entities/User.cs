namespace MarketSimApi.Domain.Entities;

public class User
{
    public Guid ID { get; set; }
    public required string UserName { get; set; }
    public required string Email { get; set; }

    // Nullable: SSO-only users (Google, etc.) have no local password.
    // SSO: external logins will live in a separate ExternalLogin entity later.
    public string? PasswordHash { get; set; }
    public DateTime Created { get; set; }
    public DateTime LastUpdated { get; set; }
    public HashSet<Role> Roles { get; set; } = new();

}
