using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Repositories;

namespace QLThueDoCuoi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "ADMIN")]
public class SanPhamController(NhanVienDb db, IWebHostEnvironment env) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var rows = await db.Query("""
            SELECT s.MaSanPham, s.TenSanPham, s.KichThuoc, s.MauSac, s.GiaThueGoi, s.SoNgayThueTrongGoi,
                   s.DuongDanAnh, s.NhanHienThi, s.NoiBat, s.TrangThai, l.TenLoaiSanPham
            FROM dbo.SanPham s
            JOIN dbo.LoaiSanPham l ON l.MaLoaiSanPham = s.MaLoaiSanPham
            ORDER BY s.MaSanPham DESC
            """);
        return View(rows);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id = null)
    {
        ViewBag.LoaiList = await db.Query("SELECT MaLoaiSanPham, TenLoaiSanPham FROM dbo.LoaiSanPham ORDER BY MaLoaiSanPham");
        if (id is > 0)
        {
            var rows = await db.Query("SELECT * FROM dbo.SanPham WHERE MaSanPham = @id", ("@id", id.Value));
            if (rows.Count == 1) return View(rows[0]);
        }
        return View(new Dictionary<string, object?>());
    }

    [HttpPost]
    public async Task<IActionResult> Save(
        int? maSanPham,
        int maLoaiSanPham,
        string tenSanPham,
        string kichThuoc,
        string? mauSac,
        decimal giaThueGoi,
        int soNgayThueTrongGoi,
        decimal giaThueMoiNgayThem,
        decimal tienCoc,
        decimal? giaKhuyenMai,
        string? moTa,
        string? duongDanAnh,
        string? nhanHienThi,
        bool noiBat,
        bool trangThai,
        IFormFile? anhUpload = null)
    {
        if (string.IsNullOrWhiteSpace(tenSanPham) || string.IsNullOrWhiteSpace(kichThuoc) || giaThueGoi < 0 || soNgayThueTrongGoi < 1)
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ Tên sản phẩm, Kích thước, Giá thuê và Số ngày gói hợp lệ.";
            return RedirectToAction(nameof(Edit), new { id = maSanPham });
        }

        var anhPath = string.IsNullOrWhiteSpace(duongDanAnh) ? null : duongDanAnh.Trim();
        if (anhUpload is { Length: > 0 })
        {
            var ext = Path.GetExtension(anhUpload.FileName).ToLowerInvariant();
            if (ext is ".jpg" or ".jpeg" or ".png" or ".webp")
            {
                var dir = Path.Combine(env.WebRootPath, "images", "san-pham", "uploads");
                Directory.CreateDirectory(dir);
                var file = $"sp_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}{ext}";
                await using var fs = System.IO.File.Create(Path.Combine(dir, file));
                await anhUpload.CopyToAsync(fs);
                anhPath = $"/images/san-pham/uploads/{file}";
            }
        }

        try
        {
            object km = giaKhuyenMai is > 0 ? giaKhuyenMai.Value : DBNull.Value;
            object mau = string.IsNullOrWhiteSpace(mauSac) ? DBNull.Value : mauSac.Trim();
            object mt = string.IsNullOrWhiteSpace(moTa) ? DBNull.Value : moTa.Trim();
            object nhan = string.IsNullOrWhiteSpace(nhanHienThi) ? DBNull.Value : nhanHienThi.Trim();
            object anh = string.IsNullOrWhiteSpace(anhPath) ? DBNull.Value : anhPath;

            if (maSanPham is > 0)
            {
                await db.Execute("""
                    UPDATE dbo.SanPham
                    SET MaLoaiSanPham = @loai,
                        TenSanPham = @ten,
                        KichThuoc = @sz,
                        MauSac = @mau,
                        GiaThueGoi = @gia,
                        SoNgayThueTrongGoi = @ngay,
                        GiaThueMoiNgayThem = @them,
                        TienCoc = @coc,
                        GiaKhuyenMai = @km,
                        MoTa = @mt,
                        DuongDanAnh = COALESCE(@anh, DuongDanAnh),
                        NhanHienThi = @nhan,
                        NoiBat = @nb,
                        TrangThai = @tt
                    WHERE MaSanPham = @id
                    """,
                    ("@id", maSanPham.Value),
                    ("@loai", maLoaiSanPham),
                    ("@ten", tenSanPham.Trim()),
                    ("@sz", kichThuoc.Trim()),
                    ("@mau", mau),
                    ("@gia", giaThueGoi),
                    ("@ngay", soNgayThueTrongGoi),
                    ("@them", giaThueMoiNgayThem),
                    ("@coc", tienCoc),
                    ("@km", km),
                    ("@mt", mt),
                    ("@anh", anh),
                    ("@nhan", nhan),
                    ("@nb", noiBat),
                    ("@tt", trangThai));
            }
            else
            {
                await db.Execute("""
                    INSERT dbo.SanPham(MaLoaiSanPham, TenSanPham, KichThuoc, MauSac, GiaThueGoi, SoNgayThueTrongGoi,
                                       GiaThueMoiNgayThem, TienCoc, GiaKhuyenMai, MoTa, DuongDanAnh, NhanHienThi, NoiBat, TrangThai)
                    VALUES (@loai, @ten, @sz, @mau, @gia, @ngay, @them, @coc, @km, @mt, @anh, @nhan, @nb, @tt)
                    """,
                    ("@loai", maLoaiSanPham),
                    ("@ten", tenSanPham.Trim()),
                    ("@sz", kichThuoc.Trim()),
                    ("@mau", mau),
                    ("@gia", giaThueGoi),
                    ("@ngay", soNgayThueTrongGoi),
                    ("@them", giaThueMoiNgayThem),
                    ("@coc", tienCoc),
                    ("@km", km),
                    ("@mt", mt),
                    ("@anh", anh),
                    ("@nhan", nhan),
                    ("@nb", noiBat),
                    ("@tt", trangThai));
            }
            TempData["Success"] = "Đã lưu thông tin sản phẩm.";
            return RedirectToAction(nameof(Index));
        }
        catch
        {
            TempData["Error"] = "Không lưu được sản phẩm. Kiểm tra lại dữ liệu nhập.";
            return RedirectToAction(nameof(Edit), new { id = maSanPham });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int id, bool bat)
    {
        await db.Execute("UPDATE dbo.SanPham SET TrangThai = @bat WHERE MaSanPham = @id", ("@id", id), ("@bat", bat));
        TempData["Success"] = "Đã cập nhật trạng thái sản phẩm.";
        return RedirectToAction(nameof(Index));
    }
}
