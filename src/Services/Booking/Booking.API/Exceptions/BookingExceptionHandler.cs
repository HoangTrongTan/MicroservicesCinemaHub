namespace Booking.API.Exceptions;

public class BookingExceptionHandler
    (ILogger<BookingExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        var (statusCode, title, detail) = exception switch
        {
            DomainException domainEx => (
                StatusCodes.Status422UnprocessableEntity,
                "Domain Rule Violation",
                domainEx.Message),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Concurrency Conflict",
                "Đơn đặt vé vừa được cập nhật bởi một thao tác khác. Vui lòng tải lại và thử lại!"),
            _ => (0, string.Empty, string.Empty)
        };

        if (statusCode == 0)
            return false; // Nhường cho CustomExceptionHandler của buildingBlock

        logger.LogWarning(exception, "Booking exception handled: {Title} - {Detail}", title, detail);

        var problemDetails = new ProblemDetails
        {
            Title = title,
            Detail = detail,
            Status = statusCode,
            Instance = httpContext.Request.Path
        };

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, ct);
        return true;
    }
}