using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.Services;
using QLThueDoCuoi.ViewModels;

namespace QLThueDoCuoi.Controllers;

public class GioThueController(DatDonService datDon, ChiNhanhRepository chiNhanh, IGioThueService dichVu, ILogger<GioThueController> log, IWebHostEnvironment env) : Controller
{
    const string LoiHeThong = "Hệ thống tạm thời chưa xử lý được giỏ thuê. Bạn vui lòng thử lại sau ít phút.";

    int MaHienTai() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ma) ? ma : 0;

    [HttpGet]
    [Authorize(Roles = "KHACHHANG")]
    public async Task<IActionResult> Index() => View(await dichVu.LayAsync(MaHienTai()));

    [HttpGet]
    [Authorize(Roles = "KHACHHANG")]
    public Task<IActionResult> Checkout(int[] chon) =>
        TrangDat(new DatDonInput { Chon = (chon ?? Array.Empty<int>()).Distinct().ToList() }); // không tự điền thông tin nhận: khách nhập tay

    private async Task<IActionResult> TrangDat(DatDonInput vao)
    {
        var gio = await dichVu.LayAsync(MaHienTai());
        if (vao.Chon.Count == 0)
        {
            TempData["ThongBaoLoi"] = "Hãy tích chọn ít nhất một sản phẩm trong giỏ để đặt thuê.";
            return RedirectToAction(nameof(Index));
        }
        gio.Dong.RemoveAll(d => !vao.Chon.Contains(d.MaChiTiet));   // chỉ đặt các món đã tích
        if (gio.Rong || gio.CoDongKhongHopLe)
        {
            TempData["ThongBaoLoi"] = "Vui lòng kiểm tra sản phẩm và ngày thuê của các món đã chọn.";
            return RedirectToAction(nameof(Index));
        }
        vao.PhienBan = DatDonInput.DauGio(gio.Dong);
        ModelState.Remove(nameof(vao.PhienBan));
        ViewBag.Gio = gio;
        ViewBag.ChiNhanh = await chiNhanh.DanhSach();
        return View("Checkout", vao);
    }

    // Đổi lỗi SQL thành thông báo dễ hiểu. Môi trường Development kèm chi tiết kỹ thuật để dò lỗi.
    string MoTaLoiSql(SqlException ex)
    {
        var tb = ex.Number switch
        {
            51000 => "Kho đang xử lý đơn khác. Bạn vui lòng bấm đặt thuê lại sau vài giây.",
            1205 => "Nhiều người đặt cùng lúc nên hệ thống chưa xử lý được. Vui lòng bấm đặt thuê lại.",
            -2 => "Hệ thống phản hồi chậm. Hãy kiểm tra mục Đơn thuê của tôi trước khi thử lại.",
            207 or 208 => "Cơ sở dữ liệu chưa cập nhật đủ cho tính năng đặt đơn. Vui lòng liên hệ quản trị viên.",
            547 => "Thông tin đơn chưa khớp quy định của hệ thống. Bạn kiểm tra lại cách nhận, ngày thuê và thanh toán.",
            _ => "Chưa thể xác nhận kết quả. Kiểm tra Đơn thuê của tôi trước khi thử lại."
        };
        return env.IsDevelopment() ? $"{tb} [SQL {ex.Number}: {ex.Message}]" : tb;
    }

    [HttpPost, Authorize(Roles = "KHACHHANG")]
    public async Task<IActionResult> Checkout(DatDonInput vao, [FromServices] EmailThongBaoService emailSvc, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var id = await datDon.TaoAsync(MaHienTai(), vao, ct);
                await emailSvc.GuiChoTaiKhoanAsync(
                    MaHienTai(),
                    "DAT_DON_MOI",
                    $"[Dragneel] Đã tiếp nhận đơn thuê #{id}",
                    $"Xin chào {vao.TenNguoiNhan},\nCảm ơn bạn đã đặt thuê trang phục tại Dragneel (Đơn #{id}). Bạn có thể theo dõi trạng thái duyệt đơn, thanh toán và lộ trình vận chuyển ngay trong mục Đơn thuê của tôi.",
                    maDonThue: id);
                await emailSvc.GuiChoAdminAsync(
                    $"Dragneel Admin · Đơn thuê mới #{id} chờ duyệt",
                    $"Khách hàng: {vao.TenNguoiNhan} · SĐT: {vao.SoDienThoaiNhan}\nHình thức nhận: {(vao.HinhThucNhan == "GIAOHANG" ? "Giao tận nơi - " + vao.DiaChiNhan : "Nhận tại cửa hàng")}\nPhương thức thanh toán: {vao.PhuongThucThanhToan}\nVào trang quản trị (Nhân viên / Admin) để duyệt đơn #{id}.");
                TempData["ThongBao"] = $"Đã đặt đơn #{id}. Bạn có thể theo dõi thanh toán tại đây.";
                // Chuyển khoản (MoMo hoặc MB/SePay): sang trang trống chỉ có cửa sổ mã QR. Tiền mặt: xem chi tiết đơn như cũ.
                if (vao.PhuongThucThanhToan == "CHUYENKHOAN") return RedirectToAction("ThanhToan", "DonThue", new { id });
                return RedirectToAction("Details", "DonThue", new { id }, "thanh-toan");
            }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
            catch (SqlException ex)
            {
                // Ghi đủ mã lỗi SQL để biết nguyên nhân thật, thay vì chỉ báo chung chung.
                log.LogError(ex, "Không thể đặt đơn thuê (SQL {Number}, state {State})", ex.Number, ex.State);
                ModelState.AddModelError("", MoTaLoiSql(ex));
            }
        }
        return await TrangDat(vao);
    }

    [HttpPost]
    [Authorize(Roles = "KHACHHANG")]
    public async Task<IActionResult> Them(ThemGioInput vao)
    {
        try
        {
            var kq = await dichVu.ThemAsync(MaHienTai(), vao);
            if (!kq.ThanhCong) return BadRequest(new { loi = kq.Loi });
            return Json(new { total = kq.Tong, ten = kq.Ten });
        }
        catch (SqlException ex)
        {
            log.LogError(ex, "Không thêm được vào giỏ thuê (SQL {Number}, state {State})", ex.Number, ex.State);
            return StatusCode(500, new { loi = LoiHeThong + $" [SQL {ex.Number}: {ex.Message}]" }); // TẠM THỜI để dò lỗi
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Không thêm được vào giỏ thuê");
            // TẠM THỜI để dò lỗi trên host: hiện loại lỗi + nội dung. Dò xong thì xóa phần sau LoiHeThong.
            return StatusCode(500, new { loi = LoiHeThong + $" [{ex.GetType().Name}: {ex.Message}]" });
        }
    }

    [HttpPost]
    [Authorize(Roles = "KHACHHANG")]
    public async Task<IActionResult> CapNhat(List<DongGioInput> dong)
    {
        try
        {
            var kq = await dichVu.CapNhatAsync(MaHienTai(), dong ?? new());
            TempData[kq.ThanhCong ? "ThongBao" : "ThongBaoLoi"] = kq.ThanhCong ? "Đã lưu thay đổi giỏ thuê." : kq.Loi;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Không cập nhật được giỏ thuê");
            TempData["ThongBaoLoi"] = LoiHeThong;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "KHACHHANG")]
    public async Task<IActionResult> Xoa(int id)
    {
        try
        {
            if (await dichVu.XoaAsync(MaHienTai(), id)) TempData["ThongBao"] = "Đã xóa sản phẩm khỏi giỏ thuê.";
            else TempData["ThongBaoLoi"] = "Không tìm thấy sản phẩm trong giỏ thuê.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Không xóa được dòng giỏ thuê");
            TempData["ThongBaoLoi"] = LoiHeThong;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "KHACHHANG")]
    public async Task<IActionResult> XoaTatCa()
    {
        try { await dichVu.XoaTatCaAsync(MaHienTai()); TempData["ThongBao"] = "Đã xóa toàn bộ giỏ thuê."; }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Không xóa được giỏ thuê");
            TempData["ThongBaoLoi"] = LoiHeThong;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "KHACHHANG")]
    public async Task<IActionResult> XoaNhieu(int[] chon)
    {
        try
        {
            if (chon is null || chon.Length == 0) TempData["ThongBaoLoi"] = "Bạn chưa chọn sản phẩm nào để xóa.";
            else
            {
                var n = await dichVu.XoaNhieuAsync(MaHienTai(), chon);
                if (n > 0) TempData["ThongBao"] = $"Đã xóa {n} sản phẩm khỏi giỏ thuê.";
                else TempData["ThongBaoLoi"] = "Không tìm thấy sản phẩm đã chọn trong giỏ thuê.";
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Không xóa được các dòng giỏ thuê");
            TempData["ThongBaoLoi"] = LoiHeThong;
        }
        return RedirectToAction(nameof(Index));
    }

    // Kiểm tra mã ưu đãi (AJAX) theo ngày thuê đang chọn trên form đặt đơn.
    [HttpPost, Authorize(Roles = "KHACHHANG")]
    public async Task<IActionResult> KiemTraMa(DatDonInput vao)
    {
        try
        {
            var (hopLe, giam, thue, tb) = await datDon.KiemTraMaAsync(MaHienTai(), vao);
            return Json(new { hopLe, soTienGiam = giam, tienThue = thue, thongBao = tb });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Không kiểm tra được mã ưu đãi");
            return StatusCode(500, new { hopLe = false, soTienGiam = 0, thongBao = "Chưa kiểm tra được mã lúc này, vui lòng thử lại." });
        }
    }
}