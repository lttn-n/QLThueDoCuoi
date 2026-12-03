using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.Services;
using System.Security.Claims;
namespace QLThueDoCuoi.Areas.NhanVien.Controllers;
[Area("NhanVien")]
[Authorize(Roles="NHANVIEN,ADMIN")]
public class ThanhToanController(ThanhToanRepository repo, ThanhToanNhanVienService service) : Controller
{
[HttpGet] public async Task<IActionResult> Index(){try{ViewBag.Orders=await repo.Orders();return View(await repo.List());}catch{TempData["Error"]="Không tải được thanh toán.";ViewBag.Orders=new List<Dictionary<string,object?>>();return View(new List<Dictionary<string,object?>>());}}
[HttpPost] public async Task<IActionResult> Record(int id,string loai,decimal tien,string pt,string? thamChieu){try{if(!ModelState.IsValid)throw new InvalidOperationException("Dữ liệu không hợp lệ.");await service.Record(id,loai,tien,pt,thamChieu);TempData["Success"]="Cập nhật thành công.";}catch(InvalidOperationException ex){TempData["Error"]=ex.Message;}catch{TempData["Error"]="Không thể cập nhật dữ liệu. Kiểm tra thông tin và thử lại.";}return RedirectToAction(nameof(Index));}

[HttpPost]
public async Task<IActionResult> DoiSoat(int id,bool duyet)
{
    try
    {
        await service.DoiSoat(id,duyet);
        TempData["Success"]=duyet ? "Đã xác nhận nhận tiền." : "Đã từ chối giao dịch.";
    }
    catch (InvalidOperationException ex) { TempData["Error"]=ex.Message; }
    return RedirectToAction(nameof(Index));
}
}
