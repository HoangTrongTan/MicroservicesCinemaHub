using Microsoft.AspNetCore.SignalR;

namespace Seating.API.Hubs;

public class SeatMapHub
    (ILogger<SeatMapHub> logger)
    : Hub<ISeatMapClient>
{
    public static string GroupName(Guid showtimeId) => $"showtime:{showtimeId}";

    public async Task JoinShowtime(Guid showtimeId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(showtimeId));
        logger.LogInformation("👀 Client {ConnId} joined room {Group}", Context.ConnectionId, GroupName(showtimeId));
    }
    public async Task LeaveShowtime(Guid showtimeId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(showtimeId));
        logger.LogInformation("👀 Client {ConnId} removed from room {Group}", Context.ConnectionId, GroupName(showtimeId));
    }
}