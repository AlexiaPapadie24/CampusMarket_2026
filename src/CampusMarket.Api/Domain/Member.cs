using CampusMarket.Api.Common;
using CampusMarket.Api.Domain.ValueObjects;

namespace CampusMarket.Api.Domain;

/// <summary>
/// Member aggregate. A member can act both as seller and as buyer.
/// </summary>
public class Member
{
    public const int MaxNameLength = 100;

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// Normalized (trimmed, lowercase) so uniqueness is effectively case-insensitive.
    /// Uniqueness itself is enforced by the repository.
    /// </summary>
    public Email Email { get; private set; } = default!;

    private Member() { } // EF Core

    public static Result<Member> Create(string? name, string? email)
    {
        var validName = ValidateName(name);
        if (!validName.IsSuccess) return Result<Member>.Failure(validName.Error!);

        var validEmail = Email.Create(email);
        if (!validEmail.IsSuccess) return Result<Member>.Failure(validEmail.Error!);

        return Result<Member>.Success(new Member
        {
            Id = Guid.NewGuid(),
            Name = validName.Value,
            Email = validEmail.Value
        });
    }

    /// <summary>Updates the editable fields of the member.</summary>
    public Result Update(string? name, string? email)
    {
        var validName = ValidateName(name);
        if (!validName.IsSuccess) return Result.Failure(validName.Error!);

        var validEmail = Email.Create(email);
        if (!validEmail.IsSuccess) return Result.Failure(validEmail.Error!);

        Name = validName.Value;
        Email = validEmail.Value;
        return Result.Success();
    }

    private static Result<string> ValidateName(string? name)
    {
        var trimmed = name?.Trim();

        if (string.IsNullOrEmpty(trimmed))
            return Result<string>.Failure(Error.Validation("Name is required.", "Member.NameEmpty"));
        if (trimmed.Length > MaxNameLength)
            return Result<string>.Failure(Error.Validation($"Name cannot exceed {MaxNameLength} characters.", "Member.NameTooLong"));

        return Result<string>.Success(trimmed);
    }
}
