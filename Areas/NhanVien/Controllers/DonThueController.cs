using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.Services;

namespace QLThueDoCuoi.Areas.NhanVien.Controllers;

[Area("NhanVien")]
[Authorize(Roles = "NHANVIEN,ADMIN")]
public class DonThueController(
    DonThueRepository repo,
    DonThueService service,
    VanChuyenRepository vcRepo,
    VanChuyenService vcService,
    EmailThongBaoService emailSvc,
    NhanVienDb db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try { return View(await repo.List()); }
        catch
        {
            TempData["Error"] = "Không tải được dữ liệu. Kiểm tra kết nối SQL Server.";
            return View(new List<Dictionary<string, object?>>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var h = await repo.Header(id);
            if (h.Count == 0) return NotFound();
            ViewBag.Order = h[0];
            ViewBag.LichSuVanChuyen = await vcRepo.LichSuVanChuyenDonAsync(id);
            ViewBag.LoTrinhVanChuyen = await vcRepo.LoTrinhTheoDonAsync(id);
            return View(await repo.Details(id));
        }
        catch
        {
            TempData["Error"] = "Không tải được đơn thuê.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    public async Task<IActionResult> Change(int id, string thaoTac, decimal phiHuHong = 0, string? ghiChu = null)
    {
        try
        {
            if (!ModelState.IsValid) throw new InvalidOperationException("Dữ liệu không hợp lệ.");
            await service.Change(id, thaoTac, phiHuHong, ghiChu);
            if (thaoTac == "duyet")
            {
                var donInfo = await db.Query("SELECT MaTaiKhoan, TenNguoiNhan FROM dbo.DonThue WHERE MaDonThue = @id", ("@id", id));
                if (donInfo.Count == 1)
                {
                    await emailSvc.GuiChoTaiKhoanAsync(
                        Convert.ToInt32(donInfo[0]["MaTaiKhoan"]),
                        "DA_DUYET_DON",
                        $"[Dragneel] Đơn #{id} đã được duyệt",
                        $"Xin chào {donInfo[0]["TenNguoiNhan"]},\nĐơn thuê #{id} của bạn đã được nhân viên Dragneel duyệt và chuyển sang bộ phận vận chuyển/chuẩn bị đồ.",
                        maDonThue: id);
                }
            }
            TempData["Success"] = "Cập nhật thành công.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch { TempData["Error"] = "Không thể cập nhật dữ liệu. Kiểm tra thông tin và thử lại."; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> XuLyDoiHang(int id, int maVanChuyen, string thaoTac, string? ghiChu = null)
    {
        try
        {
            await vcService.NhanVienXuLyDoiHangAsync(maVanChuyen, thaoTac, ghiChu);
            TempData["Success"] = "Đã cập nhật xử lý đổi hàng và đồng bộ sang bộ phận Vận chuyển.";
        }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        catch { TempData["Error"] = "Không thể xử lý yêu cầu đổi hàng."; }
        return RedirectToAction(nameof(Details), new { id });
    }
}
