using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.Services;
using System.Security.Claims;
namespace QLThueDoCuoi.Areas.NhanVien.Controllers;
[Area("NhanVien")]
[Authorize(Roles="NHANVIEN,ADMIN")]
public class HomeController(NhanVienRepository repo) : Controller
{
[HttpGet] public async Task<IActionResult> Index(){try{return View(await repo.Home());}catch{TempData["Error"]="Không tải được dữ liệu. Kiểm tra kết nối SQL Server.";return View(new List<Dictionary<string,object?>>());}}
}
