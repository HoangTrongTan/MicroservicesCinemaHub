namespace Seating.API.Services;
public record PricingResult (
    List<CheckedOutSeatItem> Seats,
    decimal TotalAmount,
    decimal DiscountAmount,
    bool IsFallbackPrice,
    string? AppliedVoucherCode
);
public enum SeatingMembershipTier
{
    TierNone = 0,
    Silver = 1,
    Gold = 2,
    Platinum = 3
}
public interface IPricingGrpcClient
{
    Task<PricingResult> CalculatePriceAsync(
        ShowtimeLayoutDto layout,
        Guid customerId,
        List<string> seatCodes,
        SeatingMembershipTier membershipTier,
        string? voucherCode,
        CancellationToken ct);
}
public class PricingGrpcClient 
    (PricingProtoService.PricingProtoServiceClient grpcClient,
    ILogger<PricingGrpcClient> logger)
    : IPricingGrpcClient
{
    public async Task<PricingResult> CalculatePriceAsync
        (ShowtimeLayoutDto layout, Guid customerId, List<string> seatCodes, SeatingMembershipTier membershipTier, string? voucherCode, CancellationToken ct)
    {
        var seatMap = layout.Seats.ToDictionary(s => s.SeatCode, StringComparer.OrdinalIgnoreCase);

        try
        {
            var request = new CalculatePriceRequest
            {
                CustomerId = customerId.ToString(),
                BasePrice = (double)layout.BasePrice,
                ShowtimeStart = Timestamp.FromDateTimeOffset(layout.StartTime),
                MembershipTier = MapMembershipToProto(membershipTier),
                VoucherCode = voucherCode ?? string.Empty
            };

            foreach (var code in seatCodes)
            {
                if (!seatMap.TryGetValue(code, out var seat))
                    throw new InvalidOperationException($"Ghế {code} không tồn tại trong layout suất chiếu {layout.ShowtimeId}!");
                request.Seats.Add(new SeatInput { SeatCode = code, SeatType = MapSeatTypeToProto(seat.Type) });
            }

            // ép cứng deadline 3s để không treo luồng chờ Pricing
            var response = await grpcClient.CalculatePriceAsync(
                request, deadline: DateTime.UtcNow.AddSeconds(3), cancellationToken: ct);

            var items = response.SeatBreakdowns.Select(i => new CheckedOutSeatItem(
                SeatCode: i.SeatCode,
                SeatType: i.SeatType.ToString(),
                OriginalPrice: (decimal)i.BasePrice,
                FinalPrice: (decimal)i.SeatFinalPrice)).ToList();

            var totalDiscount = (decimal)(response.MembershipDiscount + response.VoucherDiscount);

            var appliedVoucher = string.IsNullOrWhiteSpace(response.AppliedVoucherCode)
                ? null
                : response.AppliedVoucherCode;

            return new PricingResult(
                Seats: items,
                TotalAmount: (decimal)response.FinalTotal,
                DiscountAmount: totalDiscount,
                IsFallbackPrice: false,
                AppliedVoucherCode: appliedVoucher);

        } catch (Exception ex) when (ex is RpcException or BrokenCircuitException or TimeoutRejectedException or TimeoutException)
        {
            // Graceful Degradation: Pricing sập vẫn bán vé được = giá gốc!
            logger.LogWarning(ex,
                "Pricing.Grpc không phản hồi! Fallback về giá gốc ({BasePrice}) cho suất {ShowtimeId} 🚨",
                layout.BasePrice, layout.ShowtimeId);

            var fallbackItems = seatCodes.Select(code =>
                new CheckedOutSeatItem(code, seatMap[code].Type.ToString(), layout.BasePrice, layout.BasePrice)).ToList();

            return new PricingResult(fallbackItems, fallbackItems.Sum(s => s.FinalPrice), 0m, true, null);
        }
    }
    private static SeatTypeProto MapSeatTypeToProto(SeatType seatType) => seatType switch
    {
        SeatType.Standard => SeatTypeProto.Standard,
        SeatType.Couple => SeatTypeProto.Couple,
        SeatType.Vip => SeatTypeProto.Vip,
        _ => throw new ArgumentOutOfRangeException(
            nameof(seatType), seatType, "Loại ghế này không được phép tính giá (VD: Lối đi)!")
    };
    private static MembershipTierProto MapMembershipToProto(SeatingMembershipTier tier) => tier switch
    {
        SeatingMembershipTier.Silver => MembershipTierProto.Silver,
        SeatingMembershipTier.Gold => MembershipTierProto.Gold,
        SeatingMembershipTier.Platinum => MembershipTierProto.Platinum,
        _ => MembershipTierProto.TierNone
    };
}