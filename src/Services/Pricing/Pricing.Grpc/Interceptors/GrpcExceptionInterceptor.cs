namespace Pricing.Grpc.Interceptors;

public class GrpcExceptionInterceptor 
    (ILogger<GrpcExceptionInterceptor> logger)
    : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>
        (TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var response = await continuation(request, context);
            sw.Stop();
            logger.LogInformation("gRPC {Method} xong trong {ElapsedMs}ms ✅", context.Method, sw.ElapsedMilliseconds);
            return response;
        } catch (RpcException ex)
        {
            sw.Stop();
            logger.LogWarning(
                "gRPC {Method} trả về {StatusCode} sau {ElapsedMs}ms: {Detail}",
                context.Method, ex.StatusCode, sw.ElapsedMilliseconds, ex.Status.Detail);
            throw;
        } catch (Exception ex)
        {
            sw.Stop();
            var (statusCode, detail) = ex switch
            {
                KeyNotFoundException => (StatusCode.NotFound, ex.Message),
                ArgumentException    => (StatusCode.InvalidArgument, ex.Message),
                InvalidOperationException => (StatusCode.FailedPrecondition, ex.Message),
                DbUpdateConcurrencyException => (StatusCode.Aborted, "Voucher đang bị tranh giành, thử lại nha!"),
                OperationCanceledException => (StatusCode.Cancelled, "Request đã bị hủy hoặc quá hạn (Deadline)"),
                _ => (StatusCode.Internal, "Lỗi hệ thống nội bộ tại Pricing.Grpc")
            };

            logger.LogError(
                ex, "🔥 gRPC {Method} FAILED ({StatusCode}) sau {ElapsedMs}ms",
                context.Method, statusCode, sw.ElapsedMilliseconds);

            throw new RpcException(new Status(statusCode, ex.Message));
        }
    }
}