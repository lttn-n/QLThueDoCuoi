using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.Services;

namespace QLThueDoCuoi.Areas.VanChuyen.Controllers;

[Area("VanChuyen")]
[Authorize(Roles = "VANCHUYEN,ADMIN")]
public sealed class DonVanChuyenController(
    VanChuyenRepository repo,
    DonThueRepository donRepo,
    VanChuyenService service,
    IWebHostEnvironment env) : Controller
{
    static readonly string[] DuoiAnhHopLe = [".jpg", ".jpeg", ".png", ".webp"];

    int MaTaiKhoan() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [HttpGet]
    public async Task<IActionResult> GiaoHang()
    {
        try { return View(await repo.DanhSachGiaoHangAsync()); }
        catch
        {
            TempData["Error"] = "Không tải được danh sách giao hàng.";
            return View(new List<Dictionary<string, object?>>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> ThuHoi()
    {
        try { return View(await repo.DanhSachThuHoiAsync()); }
        catch
        {
            TempData["Error"] = "Không tải được danh sách thu hồi trả hàng.";
            return View(new List<Dictionary<string, object?>>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> DoiHang()
    {
        try
        {
            ViewBag.DonDangThue = await repo.DonDangThueDeDoiAsync();
            return View(await repo.DanhSachDoiHangAsync());
        }
        catch
        {
            TempData["Error"] = "Không tải được danh sách đổi hàng.";
            ViewBag.DonDangThue = new List<Dictionary<string, object?>>();
            return View(new List<Dictionary<string, object?>>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var header = await repo.HeaderDonAsync(id);
            if (header.Count == 0) return NotFound();
            ViewBag.Order = header[0];
            ViewBag.ChiTiet = await donRepo.Details(id);
            ViewBag.LichSuVanChuyen = await repo.LichSuVanChuyenDonAsync(id);
            ViewBag.LoTrinh = await repo.LoTrinhTheoDonAsync(id);
            return View();
        }
        catch
        {
            TempData["Error"] = "Không tải được chi tiết đơn vận chuyển.";
            return RedirectToAction(nameof(GiaoHang));
        }
    }

    [HttpPost]
    public async Task<IActionResult> BatDauGiao(int maDonThue, string? ghiChu, string? returnUrl = null)
    {
        try
        {
            await service.BatDauGiaoAsync(maDonThue, MaTaiKhoan(), ghiChu);
            TempData["Success"] = $"Đã nhận đơn #{maDonThue} đi giao cho khách.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch { TempData["Error"] = "Không thể bắt đầu giao hàng."; }
        return ChuyenHuong(returnUrl, nameof(GiaoHang));
    }

    [HttpPost]
    public async Task<IActionResult> CapNhatLoTrinh(int maVanChuyen, int maDonThue, string cotMoc, string viTri, string? ghiChu, string? returnUrl = null)
    {
        try
        {
            await service.CapNhatLoTrinhAsync(maVanChuyen, MaTaiKhoan(), cotMoc, viTri, ghiChu);
            TempData["Success"] = string.Equals(cotMoc?.Trim(), "Sắp đến nơi giao", StringComparison.OrdinalIgnoreCase)
                ? $"Đã cập nhật lộ trình ({cotMoc} · {viTri}) và gửi email thông báo cho khách!"
                : $"Đã cập nhật lộ trình: {cotMoc} · {viTri}.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch { TempData["Error"] = "Không thể cập nhật lộ trình."; }
        return ChuyenHuong(returnUrl, nameof(Details), maDonThue);
    }

    [HttpPost]
    public async Task<IActionResult> HoanThanhGiao(int maVanChuyen, int maDonThue, string? tinhTrangHang, string? ghiChu, IFormFile? anhXacNhan = null, string? returnUrl = null)
    {
        try
        {
            if (anhXacNhan is null || anhXacNhan.Length == 0)
                throw new InvalidOperationException("Vui lòng chụp hoặc tải lên ảnh xác nhận đã giao đơn hàng.");
            var duongDanAnh = await LuuAnhXacNhanAsync(maVanChuyen, anhXacNhan);
            await service.HoanThanhGiaoAsync(maVanChuyen, MaTaiKhoan(), tinhTrangHang, ghiChu, duongDanAnh);
            TempData["Success"] = $"Đơn #{maDonThue} đã giao thành công và gửi email xác nhận cho khách.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch { TempData["Error"] = "Không thể hoàn thành giao hàng."; }
        return ChuyenHuong(returnUrl, nameof(GiaoHang));
    }

    [HttpPost]
    public async Task<IActionResult> BaoGiaoThatBai(int maVanChuyen, int maDonThue, string lyDo, string? returnUrl = null)
    {
        try
        {
            await service.BaoGiaoThatBaiAsync(maVanChuyen, MaTaiKhoan(), lyDo);
            TempData["Success"] = $"Đã ghi nhận giao thất bại cho đơn #{maDonThue}.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch { TempData["Error"] = "Không thể cập nhật trạng thái thất bại."; }
        return ChuyenHuong(returnUrl, nameof(GiaoHang));
    }

    [HttpPost]
    public async Task<IActionResult> BatDauThuHoi(int maDonThue, DateTime? ngayHen, string? ghiChu, string? returnUrl = null)
    {
        try
        {
            await service.BatDauThuHoiAsync(maDonThue, MaTaiKhoan(), ngayHen, ghiChu);
            TempData["Success"] = $"Đã lên lịch thu hồi đồ cho đơn #{maDonThue} và gửi thông báo hẹn cho khách.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch { TempData["Error"] = "Không thể tạo lượt thu hồi."; }
        return ChuyenHuong(returnUrl, nameof(ThuHoi));
    }

    [HttpPost]
    public async Task<IActionResult> HoanThanhThuHoi(int maVanChuyen, int maDonThue, decimal phiHuHong = 0, string? tinhTrangHang = null, string? ghiChu = null, string? returnUrl = null)
    {
        try
        {
            await service.HoanThanhThuHoiAsync(maVanChuyen, MaTaiKhoan(), phiHuHong, tinhTrangHang, ghiChu);
            TempData["Success"] = $"Đã thu hồi đồ đơn #{maDonThue} về cửa hàng (chuyển sang Đang giặt & Hoàn tất đơn).";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch { TempData["Error"] = "Không thể hoàn thành thu hồi."; }
        return ChuyenHuong(returnUrl, nameof(ThuHoi));
    }

    [HttpPost]
    public async Task<IActionResult> TaoPhieuDoiHang(int maDonThue, string noiDungDoi, string? diaChi = null, string? returnUrl = null)
    {
        try
        {
            await service.TaoPhieuDoiHangAsync(maDonThue, MaTaiKhoan(), noiDungDoi, diaChi);
            TempData["Success"] = $"Đã tạo phiếu đổi hàng cho đơn #{maDonThue}.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch { TempData["Error"] = "Không thể tạo phiếu đổi hàng."; }
        return ChuyenHuong(returnUrl, nameof(DoiHang));
    }

    [HttpPost]
    public async Task<IActionResult> CapNhatDoiHang(int maVanChuyen, int maDonThue, string thaoTac, string? tinhTrangHang = null, string? ghiChu = null, string? returnUrl = null)
    {
        try
        {
            await service.CapNhatDoiHangAsync(maVanChuyen, MaTaiKhoan(), thaoTac, tinhTrangHang, ghiChu);
            TempData["Success"] = $"Đã cập nhật phiếu đổi hàng đơn #{maDonThue}.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch { TempData["Error"] = "Không thể cập nhật phiếu đổi hàng."; }
        return ChuyenHuong(returnUrl, nameof(DoiHang));
    }

    async Task<string?> LuuAnhXacNhanAsync(int maVanChuyen, IFormFile? file)
    {
        if (file is null || file.Length == 0) return null;
        if (file.Length > 5 * 1024 * 1024)
            throw new InvalidOperationException("Ảnh xác nhận không được vượt quá 5 MB.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!DuoiAnhHopLe.Contains(ext))
            throw new InvalidOperationException("Chỉ hỗ trợ ảnh JPG, JPEG, PNG hoặc WEBP.");

        var webRoot = string.IsNullOrWhiteSpace(env.WebRootPath)
            ? Path.Combine(env.ContentRootPath, "wwwroot")
            : env.WebRootPath;
        var dir = Path.Combine(webRoot, "uploads", "vanchuyen");
        Directory.CreateDirectory(dir);
        var fileName = $"vc-{maVanChuyen}-{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(dir, fileName);
        await using var stream = System.IO.File.Create(fullPath);
        await file.CopyToAsync(stream);
        return $"/uploads/vanchuyen/{fileName}";
    }

    IActionResult ChuyenHuong(string? returnUrl, string actionMacDinh, int? id = null)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return id.HasValue ? RedirectToAction(actionMacDinh, new { id }) : RedirectToAction(actionMacDinh);
    }
}
