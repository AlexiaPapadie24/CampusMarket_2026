using CampusMarket.Api.Common;

namespace CampusMarket.Api.Domain.ValueObjects;

public sealed record Money
{
    public decimal Amount { get; }

    private Money(decimal amount) => Amount = amount;

    public static Money Zero { get; } = new(0m);

    public static Result<Money> Create(decimal amount)
    {
        if (amount < 0)
            return Result<Money>.Failure(Error.Validation("Amount cannot be negative.", "Money.Negative"));
        if (amount > 1_000_000m)
            return Result<Money>.Failure(Error.Validation("Amount is too large.", "Money.TooLarge"));

        return Result<Money>.Success(new Money(decimal.Round(amount, 2, MidpointRounding.AwayFromZero)));
    }

    public override string ToString() => Amount.ToString("0.00");
}
