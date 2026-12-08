namespace Booking.Domain.ValueObjects;

//sealed = không cho kế thừa
public sealed record BookingCode
{
    public string Value { get; }
    private BookingCode(string value) => Value = value;
    public static BookingCode Generate()
    {
        var randomPart = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(); // lấy 6 ký tự đầu, N -> kh có dấu gạch ngang
        return new BookingCode($"CNM-{DateTimeOffset.UtcNow:yyyyMMdd}-{randomPart}");
    }
    public static BookingCode Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Mã đặt vé không được để trống!");

        return new BookingCode(value.Trim().ToUpperInvariant());
    }

    //ToString() mặc định của record trả về tên class + property
    public override string ToString() => Value;
}