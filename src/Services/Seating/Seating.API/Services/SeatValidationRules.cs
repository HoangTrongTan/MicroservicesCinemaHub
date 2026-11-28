namespace Seating.API.Services;
public record SeatValidationResult(bool IsValid, string? ErrorMessage = null)
{
    public static SeatValidationResult Ok() => new(true);
    public static SeatValidationResult Fail(string message) => new(false, message);
}
public class SeatValidationRules
{
    private const int MaxSeatsPerHold = 8;

    /// <param name="layoutSeats">Toàn bộ sơ đồ ghế của phòng chiếu</param>
    /// <param name="occupiedSeatCodes">Các ghế đã Booked hoặc đang bị người khác giữ</param>
    /// <param name="requestedSeatCodes">Các ghế user muốn giữ</param>
    public static SeatValidationResult Validate(
       IReadOnlyList<SeatLayoutItem> layoutSeats,
       IReadOnlySet<string> occupiedSeatCodes,
       IReadOnlyCollection<string> requestedSeatCodes)
    {
        if (requestedSeatCodes.Count is 0 or > MaxSeatsPerHold)
            return SeatValidationResult.Fail($"Chỉ được chọn từ 1 đến {MaxSeatsPerHold} ghế thôi nha sếp!");
        var selectedSet = new HashSet<string>(requestedSeatCodes, StringComparer.OrdinalIgnoreCase);
        if (selectedSet.Count != requestedSeatCodes.Count)
            return SeatValidationResult.Fail("Danh sách ghế bị trùng rồi kìa!");

        var layoutMap = layoutSeats.ToDictionary(s => s.SeatCode, StringComparer.OrdinalIgnoreCase);
        
        // 1. Check ghế tồn tại, không phải lối đi, và chưa bị ai hốt
        foreach (var code in selectedSet)
        {
            if (!layoutMap.TryGetValue(code, out var seat))
                return SeatValidationResult.Fail($"Ghế {code} không tồn tại trong phòng này!");

            if (seat.Type == SeatType.Aisle)
                return SeatValidationResult.Fail($"Ghế {code} là lối đi, ngồi đó chắn đường người ta đi vệ sinh à? 😂");

            if (occupiedSeatCodes.Contains(code))
                return SeatValidationResult.Fail($"Ghế {code} đã có chủ rồi!");
        }

        // 2. Check ghế couple phải chọn đủ cặp
        foreach (var code in selectedSet)
        {
            var seat = layoutMap[code];
            if (seat.Type == SeatType.Couple
                && !string.IsNullOrWhiteSpace(seat.PairSeatCode)
                && !selectedSet.Contains(seat.PairSeatCode))
            {
                return SeatValidationResult.Fail($"Ghế đôi {code} phải chọn kèm ghế {seat.PairSeatCode}, không cho xé lẻ đâu nha! 💔");
            }
        }

        // 3. Check luật "cấm để lại 1 ghế F.A" trên từng hàng mà user có đụng vào
        var touchedRows = selectedSet.Select(c => layoutMap[c].Row).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var row in touchedRows)
        {
            var rowSeats = layoutSeats
                .Where(s => s.Row.Equals(row, StringComparison.OrdinalIgnoreCase))
                .OrderBy(s => s.Column)
                .ToList();

            var orphanSeat = FindOrphanSeatInRow(rowSeats, occupiedSeatCodes, selectedSet);
            if (orphanSeat is not null)
            {
                return SeatValidationResult.Fail(
                    $"Không được bỏ trống lẻ loi ghế {orphanSeat} ở hàng {row} nha, tội nghiệp ghế F.A! 😭");
            }
        }

        return SeatValidationResult.Ok();
    }

    private static string? FindOrphanSeatInRow(
        List<SeatLayoutItem> rowSeats,
        IReadOnlySet<string> occupied,
        HashSet<string> selected)
    {
        bool IsTaken(SeatLayoutItem s) => occupied.Contains(s.SeatCode) || selected.Contains(s.SeatCode);

        for (int i = 0; i < rowSeats.Count; i ++)
        {
            var current = rowSeats[i];

            if (current.Type == SeatType.Aisle || IsTaken(current))
                continue;

            var left = i > 0 ? rowSeats[i - 1] : null;
            var right = i < rowSeats.Count - 1 ? rowSeats[i + 1] : null;

            bool leftBlocked = left is null || left.Type == SeatType.Aisle || left.Column != current.Column - 1 || IsTaken(left);
            bool rightBlocked = right is null || right.Type == SeatType.Aisle || right.Column != current.Column + 1 || IsTaken(right);

            var causedByUser = (left is not null && selected.Contains(left.SeatCode)) ||
                (right is not null && selected.Contains(right.SeatCode));

            if (leftBlocked && rightBlocked && causedByUser)
            {
                return current.SeatCode;
            }
        }
        return null;
    }
}