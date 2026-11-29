using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.Services;
using System.Security.Claims;
namespace QLThueDoCuoi.Areas.NhanVien.Controllers;
[Area("NhanVien")]
[Authorize(Roles="NHANVIEN,ADMIN")]
public class LichHenController(NhanVienRepository repo, NhanVienService service) : Controller
{
[HttpGet] public async Task<IActionResult> Index(){try{return View(await repo.Hen());}catch{TempData["Error"]="Không tải được dữ liệu. Kiểm tra kết nối SQL Server.";return View(new List<Dictionary<string,object?>>());}}
[HttpPost] public async Task<IActionResult> Update(int id,string tt,string? lyDo){try{if(!ModelState.IsValid)throw new InvalidOperationException("Dữ liệu không hợp lệ.");if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var tk))return Forbid();await service.UpdateHen(id,tt,tk,lyDo);TempData["Success"]="Cập nhật thành công.";}catch(InvalidOperationException ex){TempData["Error"]=ex.Message;}catch{TempData["Error"]="Không thể cập nhật dữ liệu. Kiểm tra thông tin và thử lại.";}return RedirectToAction(nameof(Index));}
}
