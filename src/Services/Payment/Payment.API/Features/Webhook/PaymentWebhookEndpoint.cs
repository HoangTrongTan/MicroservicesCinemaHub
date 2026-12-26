using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Net.NetworkInformation;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Payment.API.Features.Webhook;
public record PaymentWebhookPayload(
    Guid BookingId,
    string ExternalTransactionId,
    string EventType,
    string? Reason);
public class PaymentWebhookEndpoint : ICarterModule
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/payments/webhook", async (
            HttpContext httpContext,
            IConfiguration configuration,
            PaymentDbContext db,
            IPublishEndpoint publishEndpoint,
            TimeProvider timeProvider,
            ILogger<PaymentWebhookEndpoint> logger,
            CancellationToken ct) =>
        {
            //1. Bắt buộc đọc RAW body (nếu deserialize xong serialize sẽ lệch khoảng trắng -> sai chữ ký!)  
            using var reader = new StreamReader(httpContext.Request.Body, Encoding.UTF8);
            var rawBody = await reader.ReadToEndAsync(ct);

            if (!httpContext.Request.Headers.TryGetValue("X-Webhook-Signature", out var signatureHeader))
                return Results.Unauthorized();

            var webhookSecret = configuration["PaymentSettings:WebhookSecret"]
                ?? throw new InvalidOperationException("Thiếu cấu hình PaymentSettings:WebhookSecret!");
            if (!VerifyHmacSha256(rawBody, signatureHeader.ToString(), webhookSecret))
            {
                logger.LogWarning(
                    "🚨 CẢNH BÁO GIẢ MẠO WEBHOOK! Chữ ký HMAC không hợp lệ từ IP {IP}",
                    httpContext.Connection.RemoteIpAddress);

                return Results.Unauthorized();
            }

            PaymentWebhookPayload? payload;
            try
            {
                payload = JsonSerializer.Deserialize<PaymentWebhookPayload>(
                //PropertyNameCaseInsensitive = true Cho phép khớp tên thuộc tính không phân biệt hoa thường.
                rawBody, JsonOptions);
            } catch (JsonException)
            {
                return Results.BadRequest("Invalid webhook JSON payload.");
            }

            if (payload is null) return Results.BadRequest("Invalid webhook payload.");

            var payment = await db.Payments
                .OrderByDescending(p => p.CreatedAt)
                .FirstOrDefaultAsync(p => p.BookingId == payload.BookingId, ct);

            if (payment is null) return Results.NotFound();

            //Tưởng tượng thực tế với VNPay / Stripe:

            //14:00: Khách trả tiền xong 
            //→
            //→ VNPay bắn webhook payment.succeeded
            //→
            //→ DB lưu Succeeded.
            //14:05: Khách đổi ý hủy vé
            //→
            //→ hệ thống hoàn tiền xong
            //→
            //→ DB lưu Refunded.
            //14:06: Vì lúc 14:00 mạng hơi chập chờn nên VNPay tưởng bạn chưa nhận được, nó retry gửi lại y nguyên webhook payment.succeeded cũ!
            //Sao chỗ đó lại trả 200 OK(ignored = true) chứ không trả 400 Bad Request? Vì quy tắc của Stripe / VNPay: 
            //hễ endpoint bạn trả 4xx / 5xx, nó nghĩ server bạn đang lỗi nên sẽ spam retry liên tục suốt 24–72 tiếng! 
            //Trả 200 OK là để báo: "Tôi nhận được rồi, đơn này đã xong nên tôi bỏ qua, đừng gửi lại nữa!"
            if (payment.Status is PaymentStatus.Succeeded or PaymentStatus.Refunded)
                return Results.Ok(new { received  = true, ignored = true});
            var now = timeProvider.GetUtcNow();
            if (payload.EventType == "payment.succeeded")
            {
                payment.Status = PaymentStatus.Succeeded;
                payment.ExternalTransactionId = payload.ExternalTransactionId;
                await publishEndpoint.Publish(new PaymentSucceededEvent(
                    payment.Id, payment.BookingId, payment.CustomerId, payment.Amount, payment.Currency, now), ct);
                await db.SaveChangesAsync(ct);
            } else if (payload.EventType == "payment.failed" && payment.Status != PaymentStatus.Failed)
            {
                payment.Status = PaymentStatus.Failed;
                payment.FailureReason = payload.Reason ?? "Webhook reported failure";

                await publishEndpoint.Publish(new PaymentFailedEvent(
                    payment.Id, payment.BookingId, payment.CustomerId, payment.FailureReason, now), ct);
                await db.SaveChangesAsync(ct);
            }

            return Results.Ok(new { received = true });
        })
        .WithName("PaymentWebhook")
        .WithTags("Payments")
        .WithSummary("Receive signed payment gateway webhook (HMAC-SHA256)");
    }
    private static bool VerifyHmacSha256(string payload, string providedHexSignature, string secret)
    {
        // có 2 kiểu phổ biến:
        //Kiểu 1 (Hex trần): X-Webhook-Signature: a3f19c8e...
        //Kiểu 2 (Kiểu chuẩn GitHub / Meta / nhiều cổng thanh toán — đính tên thuật toán ở đầu): X-Webhook-Signature: sha256=a3f19c8e...
        //Nếu gặp Kiểu 2 mà ném thẳng vào Convert.FromHexString(...),
        //mấy ký tự s, h, = không phải số Hex (0–9, a–f) nên nó báo FormatException và từ chối 401 oan dù chữ ký hoàn toàn đúng!
        var hex = providedHexSignature.Trim();
        if (hex.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
            hex = hex[7..];

        var keyBytes = Encoding.UTF8.GetBytes(secret);
        var payloadBytes = Encoding.UTF8.GetBytes(payload);

        var expectedHash = HMACSHA256.HashData(keyBytes, payloadBytes);
        byte[] providedHash;
        try
        {
            providedHash = Convert.FromHexString(hex);
        } catch (FormatException)
        {
            return false;
        }

        // Bắt buộc dùng FixedTimeEquals thay vì "==" để chống TimingAttack
        return CryptographicOperations.FixedTimeEquals(expectedHash, providedHash);
    }
}