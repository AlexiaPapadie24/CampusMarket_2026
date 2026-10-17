namespace CampusMarket.Api.Domain;

/// <summary>
/// Member aggregate. A member can act both as seller and as buyer.
/// </summary>
public class Member
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Unique, case-insensitive. Uniqueness is enforced by the repository.</summary>
    public string Email { get; set; } = string.Empty;

    public static Member Create(string name, string email) => new()
    {
        Id = Guid.NewGuid(),
        Name = name.Trim(),
        Email = email.Trim()
    };

    /// <summary>Updates the editable fields of the member.</summary>
    public void Update(string name, string email)
    {
        Name = name.Trim();
        Email = email.Trim();
    }
}
