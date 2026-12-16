using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.ViewModels;

namespace QLThueDoCuoi.Controllers;

public class SanPhamController(SanPhamRepository repo, NhanVienDb db, ILogger<SanPhamController> log) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try { return View(await repo.LayDanhSachAsync()); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Không tải được danh sách sản phẩm");
            return View(new DanhSachSanPhamViewModel { Loi = "Không tải được danh sách sản phẩm lúc này. Vui lòng thử lại sau." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var sp = await repo.LayChiTietAsync(id);
            if (sp is null) return NotFound();

            bool coTheDanhGia = false;
            if (User.Identity?.IsAuthenticated == true && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var maTk))
            {
                var rented = await db.Query("""
                    SELECT TOP 1 1 AS Ok
                    FROM dbo.DonThue o
                    JOIN dbo.ChiTietDonThue d ON d.MaDonThue = o.MaDonThue
                    JOIN dbo.SanPham s ON s.MaSanPham = d.MaSanPham
                    WHERE o.MaTaiKhoan = @tk
                      AND o.TrangThai IN ('DANG_THUE','HOAN_TAT')
                      AND s.TenSanPham = @ten
                    """, ("@tk", maTk), ("@ten", sp.Ten));
                coTheDanhGia = rented.Count > 0;
            }
            ViewBag.CoTheDanhGia = coTheDanhGia;
            var tatCa = await repo.LayDanhSachAsync();
            ViewBag.LienQuan = tatCa.SanPham
                .Where(x => x.TenLoai == sp.TenLoai && x.TenSanPham != sp.Ten)
                .Take(4)
                .ToList();
            return View(sp);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Không tải được sản phẩm {Id}", id);
            return StatusCode(500);
        }
    }

    [HttpGet]
    public async Task<IActionResult> ChiTietNhanh(int id)
    {
        var sp = await repo.LayChiTietAsync(id);
        if (sp is null) return NotFound();
        return Json(new
        {
            id = sp.MaSanPham,
            ten = sp.Ten,
            loai = sp.TenLoai,
            mauSac = sp.MauSac,
            chatLieu = sp.ChatLieu,
            moTa = sp.MoTa,
            anh = sp.Anh,
            giaThue = sp.GiaThue,
            giaGoc = sp.GiaGoc,
            soNgayGoi = sp.SoNgayGoi,
            tienCoc = sp.TienCoc,
            sizes = sp.CacSize.Select(s => s.KichThuoc).ToArray()
        });
    }

    [HttpGet]
    public async Task<IActionResult> LichTrong(int id, int? thang = null, int? nam = null)
    {
        var vnNow = DateTime.UtcNow.AddHours(7);
        var y = nam is >= 2024 and <= 2035 ? nam.Value : vnNow.Year;
        var m = thang is >= 1 and <= 12 ? thang.Value : vnNow.Month;
        var dau = new DateTime(y, m, 1);
        var cuoi = dau.AddMonths(1).AddDays(-1);

        var rows = await db.Query("""
            SELECT d.NgayNhan, d.NgayTraDuKien
            FROM dbo.ChiTietDonThue d
            WHERE d.MaSanPham = @sp
              AND d.TrangThai IN ('GIU_CHO','DA_GIAO')
              AND d.NgayTraDuKien >= @dau AND d.NgayNhan <= @cuoi
            """, ("@sp", id), ("@dau", dau), ("@cuoi", cuoi));

        var ngayBan = new HashSet<string>();
        foreach (var r in rows)
        {
            var s = ((DateTime)r["NgayNhan"]!).Date;
            var e = ((DateTime)r["NgayTraDuKien"]!).Date;
            for (var d = s < dau ? dau : s; d <= (e > cuoi ? cuoi : e); d = d.AddDays(1))
                ngayBan.Add(d.ToString("yyyy-MM-dd"));
        }
        return Json(new { nam = y, thang = m, ngayBan = ngayBan.OrderBy(x => x).ToArray() });
    }

    [HttpGet]
    public async Task<IActionResult> DanhGia(int id)
    {
        var rows = await db.Query("""
            SELECT TOP 30 dg.SoSao, dg.NoiDung, dg.NgayTao, tk.HoTen
            FROM dbo.DanhGiaSanPham dg
            JOIN dbo.TaiKhoan tk ON tk.MaTaiKhoan = dg.MaTaiKhoan
            JOIN dbo.SanPham sp1 ON sp1.MaSanPham = dg.MaSanPham
            JOIN dbo.SanPham sp2 ON sp2.MaSanPham = @sp
            WHERE sp1.TenSanPham = sp2.TenSanPham
            ORDER BY dg.MaDanhGia DESC
            """, ("@sp", id));
        return Json(rows.Select(r => new
        {
            soSao = Convert.ToInt32(r["SoSao"]),
            noiDung = Convert.ToString(r["NoiDung"]),
            hoTen = Convert.ToString(r["HoTen"]),
            ngay = r["NgayTao"] is DateTime d ? d.AddHours(7).ToString("dd/MM/yyyy") : ""
        }));
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> GuiDanhGia(int maSanPham, int soSao, string noiDung)
    {
        if (soSao is < 1 or > 5 || string.IsNullOrWhiteSpace(noiDung))
            return BadRequest(new { loi = "Vui lòng chọn số sao (1-5) và nhập nhận xét." });
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var maTk))
            return Unauthorized();

        var daThue = await db.Query("""
            SELECT TOP 1 1 AS Ok
            FROM dbo.DonThue o
            JOIN dbo.ChiTietDonThue d ON d.MaDonThue = o.MaDonThue
            JOIN dbo.SanPham s1 ON s1.MaSanPham = d.MaSanPham
            JOIN dbo.SanPham s2 ON s2.MaSanPham = @sp
            WHERE o.MaTaiKhoan = @tk
              AND o.TrangThai IN ('DANG_THUE','HOAN_TAT')
              AND s1.TenSanPham = s2.TenSanPham
            """, ("@tk", maTk), ("@sp", maSanPham));
        if (daThue.Count == 0)
            return BadRequest(new { loi = "Chỉ khách hàng đã thuê sản phẩm này mới có thể gửi đánh giá." });

        var nd = noiDung.Trim();
        if (nd.Length > 1000) nd = nd[..1000];
        await using var c = db.OpenConnection();
        await c.OpenAsync();
        await NhanVienDb.Execute(c, null,
            "INSERT dbo.DanhGiaSanPham(MaSanPham, MaTaiKhoan, SoSao, NoiDung) VALUES (@sp, @tk, @sao, @nd)",
            ("@sp", maSanPham), ("@tk", maTk), ("@sao", soSao), ("@nd", nd));
        return Json(new { ok = true });
    }

    [HttpGet]
    public async Task<IActionResult> TimKiemNhanh(string? q)
    {
        var tuKhoa = (q ?? "").Trim();
        if (tuKhoa.Length < 2) return Json(Array.Empty<object>());
        var rows = await db.Query("""
            ;WITH x AS (
                SELECT s.MaSanPham, s.TenSanPham, l.TenLoaiSanPham, s.GiaThueGoi, s.DuongDanAnh,
                       ROW_NUMBER() OVER (PARTITION BY s.TenSanPham ORDER BY s.MaSanPham) AS rn
                FROM dbo.SanPham s
                JOIN dbo.LoaiSanPham l ON l.MaLoaiSanPham = s.MaLoaiSanPham
                WHERE s.TrangThai = 1 AND (s.TenSanPham LIKE @kw OR l.TenLoaiSanPham LIKE @kw)
            )
            SELECT TOP 6 MaSanPham, TenSanPham, TenLoaiSanPham, GiaThueGoi, DuongDanAnh
            FROM x WHERE rn = 1 ORDER BY MaSanPham
            """, ("@kw", "%" + tuKhoa + "%"));
        return Json(rows.Select(r => new
        {
            id = Convert.ToInt32(r["MaSanPham"]),
            ten = Convert.ToString(r["TenSanPham"]),
            loai = Convert.ToString(r["TenLoaiSanPham"]),
            gia = Convert.ToDecimal(r["GiaThueGoi"]),
            anh = Convert.ToString(r["DuongDanAnh"]) ?? ""
        }));
    }

    [HttpGet]
    public async Task<IActionResult> SoLuongTheoSize(int id)
    {
        var rows = await db.Query("""
            SELECT s2.KichThuoc,
                   (SELECT COUNT(*) FROM dbo.BoTrangPhuc b WHERE b.MaSanPham = s2.MaSanPham AND b.TinhTrang = 'SAN_SANG') AS ConSan
            FROM dbo.SanPham s1
            JOIN dbo.SanPham s2 ON s2.TenSanPham = s1.TenSanPham AND s2.MaLoaiSanPham = s1.MaLoaiSanPham AND s2.TrangThai = 1
            WHERE s1.MaSanPham = @id
            """, ("@id", id));
        return Json(rows.ToDictionary(
            r => Convert.ToString(r["KichThuoc"]) ?? "",
            r => Convert.ToInt32(r["ConSan"] ?? 0)));
    }

    const int SoNgayLocToiDa = 4 + Services.GioThueService.SoNgayThemToiDa;
    static DateOnly HomNay => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));

    static string? KiemTraKhoangNgay(DateOnly? tu, DateOnly? den, int toiDa)
    {
        if (tu is null || den is null) return "Vui lòng chọn cả ngày nhận và ngày trả.";
        if (tu < HomNay) return "Ngày nhận không được ở quá khứ.";
        if (den <= tu) return "Ngày trả phải sau ngày nhận.";
        if (den.Value.DayNumber - tu.Value.DayNumber > toiDa) return $"Thuê tối đa {toiDa} ngày.";
        return null;
    }

    [HttpGet]
    public async Task<IActionResult> ConHang(DateOnly? tu, DateOnly? den)
    {
        var loi = KiemTraKhoangNgay(tu, den, SoNgayLocToiDa);
        if (loi is not null) return BadRequest(new { loi });
        try
        {
            var ds = await repo.LayConHangAsync(tu!.Value, den!.Value);
            return Json(ds.GroupBy(x => x.Ten).Select(g => new { ten = g.Key, size = g.Select(x => x.KichThuoc).ToArray() }));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Không kiểm tra được sản phẩm còn trống theo ngày");
            return StatusCode(500, new { loi = "Chưa kiểm tra được ngày thuê lúc này. Vui lòng thử lại." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> KiemTraNgay(int maSanPham, string? kichThuoc, DateOnly? tu, DateOnly? den)
    {
        var loi = KiemTraKhoangNgay(tu, den, 60);
        if (loi is not null) return BadRequest(new { loi });
        try
        {
            var kq = await repo.KiemTraConHangAsync(maSanPham, kichThuoc, tu!.Value, den!.Value);
            return kq is null ? NotFound(new { loi = "Mẫu hoặc kích thước này không còn cho thuê." }) : Json(new { conLai = kq.Value.ConLai, ten = kq.Value.Ten });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Không kiểm tra được ngày thuê của sản phẩm {Id}", maSanPham);
            return StatusCode(500, new { loi = "Chưa kiểm tra được ngày thuê lúc này." });
        }
    }
}
