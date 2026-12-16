using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Repositories;

namespace QLThueDoCuoi.Areas.VanChuyen.Controllers;

[Area("VanChuyen")]
[Authorize(Roles = "VANCHUYEN,ADMIN")]
public sealed class HomeController(VanChuyenRepository repo) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            ViewBag.TongQuan = await repo.TongQuanAsync();
            var nhiemVu = await repo.NhiemVuDangChayAsync();
            return View(nhiemVu);
        }
        catch
        {
            TempData["Error"] = "Không tải được dữ liệu vận chuyển. Kiểm tra kết nối SQL Server.";
            ViewBag.TongQuan = new Dictionary<string, int>();
            return View(new List<Dictionary<string, object?>>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> DemChoXuLy()
    {
        var s = await repo.TongQuanAsync();
        Response.Headers.CacheControl = "no-store";
        return Json(new
        {
            choGiao = s.GetValueOrDefault("ChoGiao"),
            choThuHoi = s.GetValueOrDefault("ChoThuHoi"),
            doiHang = s.GetValueOrDefault("DoiHangChoXuLy")
        });
    }
}
