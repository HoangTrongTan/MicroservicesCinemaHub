namespace Booking.Domain.ValueObjects;

//Dùng readonly record struct để nằm trên Stack, không tốn rác Heap(Heap dùng GC để dọn dác)
//Stack tự giải phóng khi ra khỏi scope
public readonly record struct BookingId(Guid value)
{
    public static BookingId New() => new(Guid.NewGuid());
    public static BookingId Of(Guid value) => value == Guid.Empty
        ? throw new DomainException("BookingId không được rỗng!")
        : new(value);
}

public readonly record struct BookingItemId(Guid value)
{
    public static BookingItemId New() => new(Guid.NewGuid());
    public static BookingItemId Of(Guid value) => value == Guid.Empty
        ? throw new DomainException("BookingItemId không được rỗng")
        : new(value);
}

public readonly record struct CustomerId(Guid value)
{
    public static CustomerId Of(Guid value) => value == Guid.Empty
        ? throw new DomainException("CustomerId không được rỗng!")
        : new(value);
}
public readonly record struct ShowtimeId(Guid value)
{
    public static ShowtimeId Of(Guid value) => value == Guid.Empty
        ? throw new DomainException("ShowtimeId không được rỗng!")
        : new(value);
}
public readonly record struct MovieId(Guid value)
{
    public static MovieId Of(Guid value) => value == Guid.Empty
        ? throw new DomainException("MovieId không được rỗng!")
        : new(value);
}
public readonly record struct AuditoriumId(Guid value)
{
    public static AuditoriumId Of(Guid value) => value == Guid.Empty
        ? throw new DomainException("AuditoriumId không được rỗng!")
        : new(value);
}