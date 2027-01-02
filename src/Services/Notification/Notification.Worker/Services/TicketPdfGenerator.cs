namespace Notification.Worker.Services;
public record TicketPdfModel(
    string BookingCode,
    string CustomerEmail,
    DateTimeOffset ShowtimeStart,
    List<string> SeatCodes,
    decimal TotalAmount,
    string Currency);
public class TicketPdfGenerator
{
    public byte[] GenerateTicketPdf(TicketPdfModel model)
    {
        var qrBytes = GenerateQrCodePng(model.BookingCode);

        return DocumentPdf.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5);
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header()
                    .BorderBottom(1).BorderColor(Colors.Grey.Lighten1).PaddingBottom(10)
                    .Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("CINEMAHUB E-TICKET").FontSize(20).Bold().FontColor(Colors.Red.Darken2);
                            col.Item().Text("Xuất trình mã QR này cho nhân viên tại cửa phòng chiếu")
                                .FontSize(9).FontColor(Colors.Grey.Darken1);
                        });
                    });

                page.Content().PaddingVertical(15).Column(col =>
                {
                    col.Spacing(8);

                    col.Item().Text($"Mã đặt vé: {model.BookingCode}").FontSize(14).Bold();
                    col.Item().Text($"Khách hàng: {model.CustomerEmail}");
                    col.Item().Text($"Giờ chiếu: {model.ShowtimeStart.ToOffset(TimeSpan.FromHours(7)):HH:mm - dd/MM/yyyy} (ICT)");
                    col.Item().Text($"Ghế đã đặt: {string.Join(", ", model.SeatCodes)}").Bold();
                    //N0 định dạng số dấu phẩy, ....
                    col.Item().Text($"Tổng thanh toán: {model.TotalAmount:N0} {model.Currency}").FontColor(Colors.Green.Darken2).Bold();

                    col.Item().PaddingTop(15).AlignCenter().Column(qrCol =>
                    {
                        qrCol.Item().Width(160).Height(160).Image(qrBytes);
                        qrCol.Item().PaddingTop(5).AlignCenter().Text(model.BookingCode).FontSize(12).Bold();
                    });
                });

                page.Footer().AlignCenter()
                    .Text("Cảm ơn sếp đã chọn CinemaHub! Vui lòng đến rạp trước 15 phút.")
                    .FontSize(9).FontColor(Colors.Grey.Medium);
            });
        }).GeneratePdf();
    }
    private static byte[] GenerateQrCodePng(string content)
    {
        //using đảm bảo được dispose sau khi dùng xong, kể cả khi có exception
        //QRCodeGenerator là class implement IDisposable, nghĩa là nó giữ tài nguyên cần được giải phóng
        //(bộ nhớ không quản lý, bảng tra cứu, buffer). Dù GC sẽ dọn cuối cùng, nhưng không biết lúc nào.
        using var qrGenerator = new QRCodeGenerator();
        //ECCLevel.Q là mức sửa lỗi 25%: mã vẫn đọc được nếu bị xước, mờ,
        //hoặc che một phần. Mức càng cao thì mã càng dày, càng khó quét nhanh (L < M < Q < H)
        using var qrData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        var qrCode = new PngByteQRCode(qrData);
        //10 là số pixel cho mỗi ô vuông của mã.Số càng lớn, ảnh càng to và rõ.
        return qrCode.GetGraphic(10);
    }
}