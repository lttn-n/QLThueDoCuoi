using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Repositories;

namespace QLThueDoCuoi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "ADMIN")]
public class LoaiSanPhamController(NhanVienDb db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var rows = await db.Query("""
            SELECT l.MaLoaiSanPham, l.MaLoaiCha, l.TenLoaiSanPham, l.HienThi,
                   p.TenLoaiSanPham AS TenLoaiCha,
                   (SELECT COUNT(*) FROM dbo.SanPham s WHERE s.MaLoaiSanPham = l.MaLoaiSanPham) AS SoSanPham
            FROM dbo.LoaiSanPham l
            LEFT JOIN dbo.LoaiSanPham p ON p.MaLoaiSanPham = l.MaLoaiCha
            ORDER BY l.MaLoaiSanPham
            """);
        return View(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Save(int? id, string tenLoaiSanPham, int? maLoaiCha, bool hienThi)
    {
        if (string.IsNullOrWhiteSpace(tenLoaiSanPham) || tenLoaiSanPham.Trim().Length > 100)
        {
            TempData["Error"] = "Vui lòng nhập tên danh mục hợp lệ (tối đa 100 ký tự).";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var ten = tenLoaiSanPham.Trim();
            object cha = maLoaiCha.HasValue && maLoaiCha.Value > 0 && maLoaiCha != id ? maLoaiCha.Value : DBNull.Value;
            if (id is > 0)
            {
                await db.Execute("""
                    UPDATE dbo.LoaiSanPham
                    SET TenLoaiSanPham = @ten, MaLoaiCha = @cha, HienThi = @ht
                    WHERE MaLoaiSanPham = @id
                    """, ("@id", id.Value), ("@ten", ten), ("@cha", cha), ("@ht", hienThi));
            }
            else
            {
                await db.Execute("""
                    INSERT dbo.LoaiSanPham(TenLoaiSanPham, MaLoaiCha, HienThi)
                    VALUES (@ten, @cha, @ht)
                    """, ("@ten", ten), ("@cha", cha), ("@ht", hienThi));
            }
            TempData["Success"] = "Đã lưu danh mục sản phẩm.";
        }
        catch
        {
            TempData["Error"] = "Không lưu được danh mục. Tên danh mục có thể đã tồn tại.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int id, bool bat)
    {
        await db.Execute("UPDATE dbo.LoaiSanPham SET HienThi = @bat WHERE MaLoaiSanPham = @id", ("@id", id), ("@bat", bat));
        TempData["Success"] = "Đã cập nhật trạng thái hiển thị danh mục.";
        return RedirectToAction(nameof(Index));
    }
}
