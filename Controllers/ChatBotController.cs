using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Repositories;

namespace QLThueDoCuoi.Controllers;

[AllowAnonymous]
public sealed class ChatBotController(NhanVienDb db, IConfiguration config) : Controller
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    public sealed record HoiYeuCau(string? CauHoi);

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Hoi([FromBody] HoiYeuCau req)
    {
        var q = req?.CauHoi?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(q))
            return Json(new { traLoi = "Bạn cứ nhắn câu hỏi về váy cưới, áo dài, vest, bảng giá, khuyến mãi hoặc đơn hàng của bạn nhé!" });

        var context = await LayDuLieuCuaHangAsync();
        var apiKey = config["Gemini:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var aiReply = await ThuGoiGeminiAsync(apiKey, q, context);
            if (!string.IsNullOrWhiteSpace(aiReply))
                return Json(new { traLoi = aiReply });
        }

        var localReply = TraLoiThongMinh(q, context);
        return Json(new { traLoi = localReply });
    }

    async Task<StoreContext> LayDuLieuCuaHangAsync()
    {
        var sanPham = await db.Query("""
            SELECT TOP 12 s.TenSanPham, l.TenLoaiSanPham, s.KichThuoc, s.MauSac, s.GiaThueGoi, s.SoNgayThueTrongGoi, s.TienCoc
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

    static string TraLoiThongMinh(string q, StoreContext ctx)
    {
        var lower = q.ToLowerInvariant();

        if (lower.Contains("đơn") || lower.Contains("giao") || lower.Contains("vận chuyển") || lower.Contains("lộ trình"))
        {
            if (ctx.DonCuaKhach.Count == 0)
                return "Để kiểm tra đơn hàng và lộ trình vận chuyển trực tiếp, bạn hãy đăng nhập rồi vào mục **Đơn thuê của tôi** → bấm **Xem chi tiết & Lộ trình** nhé! Dragneel hỗ trợ giao tận nơi, theo dõi từng cột mốc và gửi email khi hàng sắp đến.";
            var sb = new StringBuilder("Đây là các đơn gần nhất của bạn:\n");
            foreach (var d in ctx.DonCuaKhach)
                sb.AppendLine($"• Đơn #{d["MaDonThue"]}: {DichTrangThai(Convert.ToString(d["TrangThai"]))} ({(Equals(d["HinhThucNhan"], "GIAOHANG") ? "Giao tận nơi" : "Nhận tại cửa hàng")})");
            sb.Append("Bạn vào mục **Đơn thuê của tôi** → bấm **Xem chi tiết & Lộ trình** để xem chi tiết từng cột mốc nhé!");
            return sb.ToString();
        }

        if (lower.Contains("khuyến mãi") || lower.Contains("giảm giá") || lower.Contains("mã") || lower.Contains("voucher"))
        {
            if (ctx.KhuyenMai.Count == 0)
                return "Hiện tại cửa hàng chưa có mã ưu đãi mới. Bạn có thể theo dõi thêm ở mục **Khuyến mãi** trên thanh menu nhé!";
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

        if (lower.Contains("địa chỉ") || lower.Contains("chi nhánh") || lower.Contains("ở đâu") || lower.Contains("cửa hàng") || lower.Contains("thử đồ"))
        {
            var sb = new StringBuilder("Dragneel hiện có các chi nhánh sau (mở cửa 08:00 – 20:00):\n");
            foreach (var cn in ctx.ChiNhanh)
                sb.AppendLine($"• **{cn["TenChiNhanh"]}**: {cn["DiaChi"]} (SĐT: {cn["SoDienThoai"]})");
            sb.Append("Bạn có thể đặt **Lịch hẹn thử đồ** trực tiếp trên web để được giữ mẫu và tư vấn riêng!");
            return sb.ToString();
        }

        if (lower.Contains("giá") || lower.Contains("thuê") || lower.Contains("váy") || lower.Contains("áo dài") || lower.Contains("vest") || lower.Contains("cọc") || lower.Contains("tư vấn"))
        {
            var loc = ctx.SanPham.Where(s =>
            {
                var loai = Convert.ToString(s["TenLoaiSanPham"])?.ToLowerInvariant() ?? "";
                var ten = Convert.ToString(s["TenSanPham"])?.ToLowerInvariant() ?? "";
                if (lower.Contains("váy")) return loai.Contains("váy") || ten.Contains("váy");
                if (lower.Contains("áo dài")) return loai.Contains("áo dài") || ten.Contains("áo dài");
                if (lower.Contains("vest")) return loai.Contains("vest") || ten.Contains("vest");
                return true;
            }).Take(4).ToList();

            var sb = new StringBuilder("Một số mẫu trang phục nổi bật tại Dragneel:\n");
            foreach (var s in loc)
            {
                sb.AppendLine($"• **{s["TenSanPham"]}** ({s["TenLoaiSanPham"]}, Size {s["KichThuoc"]}, {s["MauSac"]}): {Convert.ToDecimal(s["GiaThueGoi"]):N0} đ / {s["SoNgayThueTrongGoi"]} ngày (Cọc: {Convert.ToDecimal(s["TienCoc"]):N0} đ)");
            }
            sb.Append("Mỗi gói thuê tiêu chuẩn từ 3–4 ngày và đã bao gồm vệ sinh. Bạn muốn tìm mẫu theo size hay phong cách nào ạ?");
            return sb.ToString();
        }

        return "Xin chào! Mình là **Trợ lý AI Dragneel** ✨. Mình có thể giúp bạn:\n• Tư vấn váy cưới, áo dài, vest & bảng giá cọc\n• Xem mã khuyến mãi đang có\n• Tra cứu địa chỉ chi nhánh & đặt lịch thử đồ\n• Kiểm tra tình trạng đơn thuê & lộ trình giao hàng\nBạn đang quan tâm đến mục nào ạ?";
    }

    static async Task<string?> ThuGoiGeminiAsync(string apiKey, string cauHoi, StoreContext ctx)
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("Bạn là Trợ lý AI tư vấn sang trọng, thân thiện của cửa hàng cho thuê đồ cưới Dragneel. Trả lời ngắn gọn bằng tiếng Việt.");
            sb.AppendLine("Chi nhánh:");
            foreach (var c in ctx.ChiNhanh) sb.AppendLine($"- {c["TenChiNhanh"]}: {c["DiaChi"]} ({c["SoDienThoai"]})");
            sb.AppendLine("Sản phẩm tiêu biểu:");
            foreach (var s in ctx.SanPham.Take(8)) sb.AppendLine($"- {s["TenSanPham"]} ({s["TenLoaiSanPham"]}, Size {s["KichThuoc"]}): {Convert.ToDecimal(s["GiaThueGoi"]):N0}đ/{s["SoNgayThueTrongGoi"]} ngày");
            sb.AppendLine("Khuyến mãi:");
            foreach (var k in ctx.KhuyenMai) sb.AppendLine($"- {k["MaUuDai"]}: {k["TenKhuyenMai"]}");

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
