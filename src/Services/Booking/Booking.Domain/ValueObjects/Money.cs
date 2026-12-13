namespace Booking.Domain.ValueObjects;

public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }
    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }
    public static Money Zero(string currency = "VND") => Of(0m, currency);
    public static Money Vnd(decimal amount) => Of(amount, "VND");
    public static Money Of(decimal amount, string currency)
    {
        if (amount < 0)
            throw new DomainException("Số tiền không được âm!");
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new DomainException("Mã tiền tệ phải gồm đúng 3 ký tự (VD: VND, USD)!");

        return new Money(amount, currency);
    }
    public static Money operator +(Money a, Money b)
    {
        EnsureSameCurrency(a, b);
        return new Money(a.Amount + b.Amount, a.Currency);
    }
    public static Money operator -(Money a, Money b)
    {
        EnsureSameCurrency(a, b);
        if (a.Amount < b.Amount)
            throw new DomainException("Không thể trừ ra số tiền âm!");
        return new Money(a.Amount - b.Amount, a.Currency);
    }
    private static void EnsureSameCurrency(Money a, Money b)
    {
        if (a.Currency != b.Currency)
            throw new DomainException("$\"Lệch đơn vị tiền tệ: {a.Currency} vs {b.Currency}!");
    }
}