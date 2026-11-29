using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.Services;
using System.Security.Claims;
namespace QLThueDoCuoi.Areas.NhanVien.Controllers;
[Area("NhanVien")]
[Authorize(Roles="NHANVIEN,ADMIN")]
public class DonThueController(DonThueRepository repo, DonThueService service) : Controller
{
[HttpGet] public async Task<IActionResult> Index(){try{return View(await repo.List());}catch{TempData["Error"]="Không tải được dữ liệu. Kiểm tra kết nối SQL Server.";return View(new List<Dictionary<string,object?>>());}}
[HttpGet] public async Task<IActionResult> Details(int id){try{var h=await repo.Header(id);if(h.Count==0)return NotFound();ViewBag.Order=h[0];return View(await repo.Details(id));}catch{TempData["Error"]="Không tải được đơn thuê.";return RedirectToAction(nameof(Index));}}
[HttpPost] public async Task<IActionResult> Change(int id,string thaoTac,decimal phiHuHong=0,string? ghiChu=null){try{if(!ModelState.IsValid)throw new InvalidOperationException("Dữ liệu không hợp lệ.");await service.Change(id,thaoTac,phiHuHong,ghiChu);TempData["Success"]="Cập nhật thành công.";}catch(InvalidOperationException ex){TempData["Error"]=ex.Message;}catch{TempData["Error"]="Không thể cập nhật dữ liệu. Kiểm tra thông tin và thử lại.";}return RedirectToAction(nameof(Details),new {id});}
}
