using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.Services;
using System.Security.Claims;
namespace QLThueDoCuoi.Areas.NhanVien.Controllers;
[Area("NhanVien")]
[Authorize(Roles="NHANVIEN,ADMIN")]
public class LichHenController(
    NhanVienRepository repo,
    NhanVienService service,
    EmailThongBaoService emailSvc,
    NhanVienDb db) : Controller
{
[HttpGet] public async Task<IActionResult> Index(){try{return View(await repo.Hen());}catch{TempData["Error"]="Không tải được dữ liệu. Kiểm tra kết nối SQL Server.";return View(new List<Dictionary<string,object?>>());}}
[HttpPost] public async Task<IActionResult> Update(int id,string tt,string? lyDo){try{if(!ModelState.IsValid)throw new InvalidOperationException("Dữ liệu không hợp lệ.");if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var tk))return Forbid();await service.UpdateHen(id,tt,tk,lyDo);if(tt is "DA_XAC_NHAN" or "DA_HUY"){var rows=await db.Query("SELECT l.MaTaiKhoan,l.HoTenLienHe,l.ThoiDiemHen,sp.TenSanPham FROM dbo.LichHenThuDo l JOIN dbo.SanPham sp ON sp.MaSanPham=l.MaSanPham WHERE l.MaLichHen=@id",("@id",id));if(rows.Count==1){var r=rows[0];var khId=Convert.ToInt32(r["MaTaiKhoan"]);var tg=Convert.ToDateTime(r["ThoiDiemHen"]).AddHours(7).ToString("dd/MM/yyyy HH:mm");var tieuDe=tt=="DA_XAC_NHAN"?$"[Dragneel] Lịch hẹn thử đồ #{id} đã được xác nhận":$"[Dragneel] Lịch hẹn thử đồ #{id} đã bị hủy";var noiDung=tt=="DA_XAC_NHAN"?$"Xin chào {r["HoTenLienHe"]},\nLịch hẹn thử mẫu {r["TenSanPham"]} lúc {tg} của bạn đã được nhân viên Dragneel xác nhận.":$"Xin chào {r["HoTenLienHe"]},\nLịch hẹn thử mẫu {r["TenSanPham"]} lúc {tg} đã được hủy. Lý do: {lyDo}";await emailSvc.GuiChoTaiKhoanAsync(khId,"LICH_HEN_"+tt,tieuDe,noiDung,maLichHen:id);}}TempData["Success"]="Cập nhật thành công.";}catch(InvalidOperationException ex){TempData["Error"]=ex.Message;}catch{TempData["Error"]="Không thể cập nhật dữ liệu. Kiểm tra thông tin và thử lại.";}return RedirectToAction(nameof(Index));}
}
