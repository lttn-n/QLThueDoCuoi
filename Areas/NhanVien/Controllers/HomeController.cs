using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.Services;
using System.Security.Claims;
namespace QLThueDoCuoi.Areas.NhanVien.Controllers;
[Area("NhanVien")]
[Authorize(Roles="NHANVIEN,ADMIN")]
public class HomeController(NhanVienRepository repo, NhanVienDb db) : Controller
{
[HttpGet] public async Task<IActionResult> Index(){try{return View(await repo.Home());}catch{TempData["Error"]="Không tải được dữ liệu. Kiểm tra kết nối SQL Server.";return View(new List<Dictionary<string,object?>>());}}
[HttpGet] public async Task<IActionResult> DemChoXuLy(){
    var rows = await db.Query("""
        SELECT
            (SELECT COUNT(*) FROM dbo.DonThue WHERE TrangThai = 'CHO_XAC_NHAN') AS ChoDuyet,
            (SELECT COUNT(*) FROM dbo.VanChuyenDon WHERE LoaiNhiemVu = 'DOI_HANG' AND TrangThai IN ('CHO_DUYET','DA_LAY_VE_SHOP')) AS DoiHang
        """);
    var r = rows.FirstOrDefault() ?? new();
    Response.Headers.CacheControl = "no-store";
    return Json(new { choDuyet = Convert.ToInt32(r.GetValueOrDefault("ChoDuyet") ?? 0), doiHang = Convert.ToInt32(r.GetValueOrDefault("DoiHang") ?? 0) });
}
}
