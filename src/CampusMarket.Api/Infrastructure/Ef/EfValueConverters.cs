using CampusMarket.Api.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>
/// Persists <see cref="Email"/> as its normalized (trimmed, lowercase) string. Stored values
/// were produced by <see cref="Email.Create"/>, so reading them back through it cannot fail.
/// </summary>
internal sealed class EmailConverter : ValueConverter<Email, string>
{
    public EmailConverter()
        : base(email => email.Value, value => Email.Create(value).Value)
    {
    }
}

/// <summary>
/// Persists <see cref="Money"/> as its <see cref="decimal"/> amount (never <see cref="double"/>).
/// SQLite has no decimal storage class; the provider stores decimals as invariant-culture TEXT,
/// which round-trips every supported value (0..1,000,000 with two decimals) exactly.
/// </summary>
internal sealed class MoneyConverter : ValueConverter<Money, decimal>
{
    public MoneyConverter()
        : base(money => money.Amount, amount => Money.Create(amount).Value)
    {
    }
}

internal sealed class NullableMoneyConverter : ValueConverter<Money?, decimal>
{
    public NullableMoneyConverter()
        // EF Core bypasses converters for null values, so the value expression receives a Money instance.
        : base(money => money!.Amount, amount => Money.Create(amount).Value)
    {
    }
}
