using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Repositories;

namespace QLThueDoCuoi.Controllers;

[AllowAnonymous]
public sealed class ChatBotController(NhanVienDb db, IConfiguration config) : Controller
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    public sealed record ChatTurn(string Role, string Text);
    public sealed record HoiYeuCau(string? CauHoi, List<ChatTurn>? LichSu = null);

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Hoi([FromBody] HoiYeuCau req)
    {
        var q = req?.CauHoi?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(q))
            return Json(new { traLoi = "Bạn cứ nhắn câu hỏi về váy cưới, áo dài, vest, size, khuyến mãi hoặc đơn hàng của bạn nhé!" });

        var context = await LayDuLieuCuaHangAsync();
        var apiKey = config["Gemini:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var aiReply = await ThuGoiGeminiAsync(apiKey, q, req?.LichSu, context);
            if (!string.IsNullOrWhiteSpace(aiReply))
                return Json(new { traLoi = aiReply });
        }

        var localReply = TraLoiThongMinh(q, req?.LichSu, context);
        return Json(new { traLoi = localReply });
    }

    async Task<StoreContext> LayDuLieuCuaHangAsync()
    {
        var sanPham = await db.Query("""
            SELECT s.MaSanPham, s.TenSanPham, l.TenLoaiSanPham, s.KichThuoc, s.MauSac, s.GiaThueGoi, s.SoNgayThueTrongGoi, s.TienCoc
            FROM dbo.SanPham s
            JOIN dbo.LoaiSanPham l ON l.MaLoaiSanPham = s.MaLoaiSanPham
            WHERE s.TrangThai = 1
            ORDER BY s.NoiBat DESC, s.MaSanPham
            """);

        var chiNhanh = await db.Query("SELECT TenChiNhanh, DiaChi, SoDienThoai FROM dbo.ChiNhanh WHERE TrangThai = 1");
        var khuyenMai = await db.Query("""
            SELECT MaUuDai, TenKhuyenMai, HinhThucGiam, GiaTriGiam
            FROM dbo.KhuyenMai
            WHERE TrangThai = 1 AND NgayKetThuc > SYSUTCDATETIME()
            """);

        List<Dictionary<string, object?>> donCuaKhach = new();
        if (User.Identity?.IsAuthenticated == true && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var maTk))
        {
            donCuaKhach = await db.Query("""
                SELECT TOP 5 MaDonThue, TrangThai, HinhThucNhan, NgayDat
                FROM dbo.DonThue
                WHERE MaTaiKhoan = @tk
                ORDER BY MaDonThue DESC
                """, ("@tk", maTk));
        }

        return new StoreContext(sanPham, chiNhanh, khuyenMai, donCuaKhach);
    }

    static string TraLoiThongMinh(string q, List<ChatTurn>? lichSu, StoreContext ctx)
    {
        var lower = q.ToLowerInvariant().Trim();

        // 1. Chào hỏi, hỏi thăm, cảm ơn, tạm biệt
        if (Regex.IsMatch(lower, @"^(chào|xin chào|hello|hi|hey|alo|ad ơi|shop ơi)\b"))
            return "Chào bạn! Mình là **Trợ lý AI Dragneel** ✨ Rất vui được trò chuyện cùng bạn. Hôm nay bạn đang tìm váy cưới, áo dài, vest chú rể hay muốn kiểm tra đơn thuê / lịch thử đồ ạ?";

        if (lower.Contains("bạn tên gì") || lower.Contains("bạn là ai") || lower.Contains("làm được gì"))
            return "Mình là **Trợ lý AI Dragneel** — tư vấn viên riêng của Dragneel Wedding Rental! Mình có thể tìm mẫu theo tên hoặc ngân sách, gợi ý size theo chiều cao/cân nặng, báo mã giảm giá, giải đáp chính sách cọc/đổi/trả và kiểm tra đơn hàng của bạn.";

        if (Regex.IsMatch(lower, @"\b(cảm ơn|thanks|thank you|tks|iu|ok|oke|được rồi|tuyệt)\b") && lower.Length < 45)
            return "Dạ không có chi ạ! Nếu cần xem thêm mẫu váy, đặt lịch thử đồ hay hỏi gì thêm thì bạn cứ nhắn mình bất cứ lúc nào nhé ✨";

        if (Regex.IsMatch(lower, @"\b(tạm biệt|bye|bb)\b"))
            return "Chúc bạn có những khoảnh khắc thật lộng lẫy và hạnh phúc! Hẹn gặp lại bạn tại **Dragneel** nha ♛";

        // 2. Tư vấn size theo chiều cao / cân nặng
        if (lower.Contains("size") || lower.Contains("cân nặng") || lower.Contains("chiều cao") || Regex.IsMatch(lower, @"\d+\s*(kg|ký|cm|m\d)"))
        {
            var kgMatch = Regex.Match(lower, @"(\d{2,3})\s*(kg|ký)");
            if (kgMatch.Success && int.TryParse(kgMatch.Groups[1].Value, out var kg))
            {
                var sz = kg < 47 ? "S" : kg <= 55 ? "M" : kg <= 64 ? "L" : "XL";
                return $"Với cân nặng khoảng **{kg} kg**, bạn sẽ mặc vừa đẹp **Size {sz}** tại Dragneel! Khi đến thử đồ, thợ may của shop còn **miễn phí chỉnh eo và lai váy** theo số đo thực tế của bạn nữa nhé.";
            }
            if (lower.Contains("size") || lower.Contains("số đo"))
                return "Dragneel có đủ các size **S (42–47kg)**, **M (48–55kg)**, **L (56–64kg)**, **XL (65–74kg)** và **Freesize** cho phụ kiện. Bạn cho mình biết chiều cao và cân nặng để mình gợi ý size chuẩn nhất nhé!";
        }

        // 3. Tìm đích danh tên sản phẩm nếu khách nhắc tới
        var matchedByName = ctx.SanPham
            .Where(s =>
            {
                var ten = Convert.ToString(s["TenSanPham"])?.ToLowerInvariant() ?? "";
                var words = ten.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 3);
                return words.Any(w => w is not ("váy" or "cưới" or "dài" or "nam" or "set" or "phụ" or "kiện") && lower.Contains(w));
            })
            .GroupBy(s => Convert.ToString(s["TenSanPham"]))
            .Select(g => g.First())
            .Take(4)
            .ToList();

        if (matchedByName.Count > 0)
        {
            var sb = new StringBuilder("Mình tìm thấy mẫu bạn đang nhắc tới tại Dragneel:\n");
            foreach (var s in matchedByName)
            {
                sb.AppendLine($"• **{s["TenSanPham"]}** ({s["TenLoaiSanPham"]}, Size {s["KichThuoc"]}, màu {s["MauSac"]}): **{Convert.ToDecimal(s["GiaThueGoi"]):N0} đ** / {s["SoNgayThueTrongGoi"]} ngày (Cọc: {Convert.ToDecimal(s["TienCoc"]):N0} đ)");
            }
            sb.Append("Bạn có thể bấm vào mục **Sản phẩm** hoặc đặt **Lịch hẹn thử đồ** để thử trực tiếp mẫu này nhé!");
            return sb.ToString();
        }

        // 4. Đơn hàng & vận chuyển
        if (lower.Contains("đơn") || lower.Contains("giao") || lower.Contains("vận chuyển") || lower.Contains("lộ trình") || lower.Contains("ship"))
        {
            if (ctx.DonCuaKhach.Count == 0)
                return "Để kiểm tra đơn hàng và lộ trình vận chuyển trực tiếp, bạn hãy đăng nhập rồi vào mục **Đơn thuê của tôi** → bấm **Xem chi tiết & Lộ trình** nhé! Dragneel hỗ trợ giao tận nơi, cập nhật từng chặng và gửi thông báo khi hàng sắp đến.";
            var sb = new StringBuilder("Đây là các đơn gần nhất của bạn:\n");
            foreach (var d in ctx.DonCuaKhach)
                sb.AppendLine($"• Đơn **#{d["MaDonThue"]}**: {DichTrangThai(Convert.ToString(d["TrangThai"]))} ({(Equals(d["HinhThucNhan"], "GIAOHANG") ? "Giao tận nơi" : "Nhận tại cửa hàng")})");
            sb.Append("Bạn vào mục **Đơn thuê của tôi** → bấm **Xem chi tiết & Lộ trình** để xem chi tiết từng cột mốc nhé!");
            return sb.ToString();
        }

        // 5. Chính sách đổi, trả, cọc, hủy, thanh toán, giặt ủi
        if (lower.Contains("đổi") || lower.Contains("chật") || lower.Contains("rộng"))
            return "Nếu nhận đồ mà bị chật/rộng hoặc muốn đổi mẫu, bạn vào **Đơn thuê của tôi** → mở đơn đang thuê → nhập lý do bấm **Yêu cầu đổi hàng**. Nhân viên duyệt xong sẽ điều phối vận chuyển tới đổi tận nơi cho bạn!";

        if (lower.Contains("thanh toán") || lower.Contains("chuyển khoản") || lower.Contains("momo") || lower.Contains("sepay") || lower.Contains("tiền mặt") || lower.Contains("cọc"))
            return "Dragneel hỗ trợ thanh toán qua **QR SePay**, **MoMo** và **Tiền mặt**. Khi nhận đồ cần đặt cọc theo từng mẫu (được hoàn lại 100% khi trả đồ nguyên vẹn đúng hẹn).";

        if (lower.Contains("hủy"))
            return "Bạn có thể hủy đơn khi đơn ở trạng thái *Chờ xác nhận* hoặc *Đã xác nhận* ngay trong mục **Đơn thuê của tôi**, và hủy lịch thử đồ ngay cạnh nút *Xem chi tiết* ở mục **Lịch hẹn thử đồ**.";

        if (lower.Contains("giặt") || lower.Contains("vệ sinh") || lower.Contains("trả trễ") || lower.Contains("hư"))
            return "Tất cả trang phục tại Dragneel đều được **giặt hấp, khử khuẩn miễn phí** trước khi giao và sau khi thu hồi. Bạn chỉ cần giữ trang phục sạch sẽ cơ bản và trả đúng ngày hẹn trên hợp đồng để không phát sinh phí trả trễ nhé.";

        // 6. Khuyến mãi
        if (lower.Contains("khuyến mãi") || lower.Contains("giảm giá") || lower.Contains("mã") || lower.Contains("voucher") || lower.Contains("ưu đãi"))
        {
            if (ctx.KhuyenMai.Count == 0)
                return "Hiện tại cửa hàng chưa có mã ưu đãi mới. Bạn theo dõi thêm ở mục **Khuyến mãi** trên thanh menu nhé!";
            var sb = new StringBuilder("Các mã ưu đãi đang áp dụng tại Dragneel:\n");
            foreach (var k in ctx.KhuyenMai)
            {
                var giam = Equals(k["HinhThucGiam"], "PHANTRAM")
                    ? $"{Convert.ToDecimal(k["GiaTriGiam"]):N0}%"
                    : $"{Convert.ToDecimal(k["GiaTriGiam"]):N0} đ";
                sb.AppendLine($"• **{k["MaUuDai"]}**: {k["TenKhuyenMai"]} (giảm {giam})");
            }
            return sb.ToString().TrimEnd();
        }

        // 7. Địa chỉ, chi nhánh, lịch thử đồ, giờ mở cửa
        if (lower.Contains("địa chỉ") || lower.Contains("chi nhánh") || lower.Contains("ở đâu") || lower.Contains("cửa hàng") || lower.Contains("thử đồ") || lower.Contains("giờ") || lower.Contains("mở cửa") || lower.Contains("lịch"))
        {
            var sb = new StringBuilder("Dragneel mở cửa **08:00 – 20:00** mỗi ngày tại các chi nhánh:\n");
            foreach (var cn in ctx.ChiNhanh)
                sb.AppendLine($"• **{cn["TenChiNhanh"]}**: {cn["DiaChi"]} (SĐT: {cn["SoDienThoai"]})");
            sb.Append("Bạn có thể bấm **Đặt lịch thử đồ** ngay trên web để được giữ mẫu và thử riêng tư!");
            return sb.ToString();
        }

        // 8. Lọc sản phẩm theo loại hoặc tầm giá
        if (lower.Contains("giá") || lower.Contains("thuê") || lower.Contains("váy") || lower.Contains("áo dài") || lower.Contains("vest") || lower.Contains("phụ kiện") || lower.Contains("triệu") || lower.Contains("rẻ") || lower.Contains("mẫu") || lower.Contains("tư vấn"))
        {
            var distinct = ctx.SanPham
                .GroupBy(s => Convert.ToString(s["TenSanPham"]))
                .Select(g => g.First());

            var loc = distinct.Where(s =>
            {
                var loai = Convert.ToString(s["TenLoaiSanPham"])?.ToLowerInvariant() ?? "";
                var ten = Convert.ToString(s["TenSanPham"])?.ToLowerInvariant() ?? "";
                var gia = Convert.ToDecimal(s["GiaThueGoi"]);
                if (lower.Contains("dưới 2")) return gia < 2000000;
                if (lower.Contains("trên 4")) return gia > 4000000;
                if (lower.Contains("váy")) return loai.Contains("váy") || ten.Contains("váy");
                if (lower.Contains("áo dài")) return loai.Contains("áo dài") || ten.Contains("áo dài");
                if (lower.Contains("vest")) return loai.Contains("vest") || ten.Contains("vest");
                if (lower.Contains("phụ kiện")) return loai.Contains("phụ kiện");
                return true;
            });

            if (lower.Contains("rẻ")) loc = loc.OrderBy(s => Convert.ToDecimal(s["GiaThueGoi"]));

            var top = loc.Take(4).ToList();
            if (top.Count == 0)
                return "Hiện chưa có mẫu nào khớp đúng tiêu chí đó, bạn thử điều chỉnh mức giá hoặc xem toàn bộ trong mục **Sản phẩm** nhé!";

            var sb = new StringBuilder("Một số mẫu trang phục phù hợp tại Dragneel:\n");
            foreach (var s in top)
            {
                sb.AppendLine($"• **{s["TenSanPham"]}** ({s["TenLoaiSanPham"]}, Size {s["KichThuoc"]}): **{Convert.ToDecimal(s["GiaThueGoi"]):N0} đ** / {s["SoNgayThueTrongGoi"]} ngày (Cọc: {Convert.ToDecimal(s["TienCoc"]):N0} đ)");
            }
            sb.Append("Bạn muốn mình tư vấn thêm về size hay đặt lịch thử mẫu nào không ạ?");
            return sb.ToString();
        }

        // 9. Phản hồi tự nhiên theo đúng câu người dùng vừa nhắn
        return $"Mình đã nhận được câu hỏi *\"{q}\"* của bạn rồi ạ! Hiện mình chuyên hỗ trợ tư vấn trực tiếp về **mẫu váy cưới / áo dài / vest**, **bảng giá & tiền cọc**, **gợi ý size theo số đo**, **mã khuyến mãi**, **đặt lịch thử đồ** và **lộ trình đơn hàng**. Bạn muốn mình kiểm tra chi tiết phần nào cho bạn ngay bây giờ ạ?";
    }

    static async Task<string?> ThuGoiGeminiAsync(string apiKey, string cauHoi, List<ChatTurn>? lichSu, StoreContext ctx)
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("Bạn là Trợ lý AI tư vấn sang trọng, thân thiện, trả lời tự nhiên đúng trọng tâm câu hỏi của khách tại cửa hàng cho thuê đồ cưới Dragneel.");
            sb.AppendLine("Chi nhánh (mở cửa 08:00 - 20:00):");
            foreach (var c in ctx.ChiNhanh) sb.AppendLine($"- {c["TenChiNhanh"]}: {c["DiaChi"]} ({c["SoDienThoai"]})");
            sb.AppendLine("Sản phẩm tiêu biểu:");
            foreach (var s in ctx.SanPham.GroupBy(x => x["TenSanPham"]).Select(g => g.First()).Take(12))
                sb.AppendLine($"- {s["TenSanPham"]} ({s["TenLoaiSanPham"]}, Size {s["KichThuoc"]}): {Convert.ToDecimal(s["GiaThueGoi"]):N0}đ/{s["SoNgayThueTrongGoi"]} ngày (cọc {Convert.ToDecimal(s["TienCoc"]):N0}đ)");
            sb.AppendLine("Khuyến mãi:");
            foreach (var k in ctx.KhuyenMai) sb.AppendLine($"- {k["MaUuDai"]}: {k["TenKhuyenMai"]}");

            if (lichSu is { Count: > 0 })
            {
                sb.AppendLine("\nLịch sử trò chuyện gần đây:");
                foreach (var t in lichSu.TakeLast(6))
                    sb.AppendLine($"{(t.Role == "user" ? "Khách" : "Trợ lý")}: {t.Text}");
            }

            var body = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = sb + "\nKhách hỏi: " + cauHoi } } }
                }
            };
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={Uri.EscapeDataString(apiKey)}";
            using var res = await Http.PostAsJsonAsync(url, body);
            if (!res.IsSuccessStatusCode) return null;
            using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync());
            return doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();
        }
        catch
        {
            return null;
        }
    }

    static string DichTrangThai(string? tt) => tt switch
    {
        "CHO_XAC_NHAN" => "Chờ xác nhận",
        "DA_XAC_NHAN" => "Đã xác nhận",
        "DANG_THUE" => "Đang thuê",
        "HOAN_TAT" => "Hoàn tất",
        "DA_HUY" => "Đã hủy",
        _ => tt ?? ""
    };

    sealed record StoreContext(
        List<Dictionary<string, object?>> SanPham,
        List<Dictionary<string, object?>> ChiNhanh,
        List<Dictionary<string, object?>> KhuyenMai,
        List<Dictionary<string, object?>> DonCuaKhach);
}
