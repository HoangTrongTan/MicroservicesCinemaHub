namespace Seating.API.Models;

public enum SeatType
{
    Standard = 0,
    Vip = 1,
    Couple = 2,
    Aisle = 3
}

public enum SeatStatus
{
    Available = 0,
    Held = 1,
    Booked = 2
}