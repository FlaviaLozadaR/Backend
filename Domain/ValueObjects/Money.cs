namespace EcommerceUpsa.Domain.ValueObjects;

public record Money(decimal Amount)
{
    public static Money From(decimal amount) => new(amount < 0 ? 0 : amount);
    public decimal Value => Amount;
}