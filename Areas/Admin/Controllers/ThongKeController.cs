using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Repositories;

namespace QLThueDoCuoi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "ADMIN")]
public class ThongKeController(NhanVienDb db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            var stats = await db.Query("""
                SELECT
                    (SELECT COUNT(*) FROM dbo.DonThue WHERE TrangThai = 'CHO_XAC_NHAN') AS ChoXacNhan,
                    (SELECT COUNT(*) FROM dbo.LichHenThuDo WHERE TrangThai IN ('CHO_XAC_NHAN','DA_XAC_NHAN') AND ThoiDiemHen >= SYSUTCDATETIME()) AS LichHenSapToi,
                    (SELECT COALESCE(SUM(CASE WHEN LoaiGiaoDich='THU_COC' THEN SoTien WHEN LoaiGiaoDich='HOAN_COC' THEN -SoTien ELSE 0 END),0) FROM dbo.ThanhToan WHERE TrangThai='THANH_CONG') AS TienCocGiu,
                    (SELECT COALESCE(SUM(CASE WHEN LoaiGiaoDich IN ('THU_THUE','THU_PHUPHI') THEN SoTien WHEN LoaiGiaoDich IN ('HOAN_THUE','HOAN_PHUPHI') THEN -SoTien ELSE 0 END),0) FROM dbo.ThanhToan WHERE TrangThai='THANH_CONG') AS DoanhThu
                """);
            ViewBag.Stats = stats.FirstOrDefault() ?? new Dictionary<string, object?>();

            ViewBag.TopSanPham = await db.Query("""
                SELECT TOP 5 d.MaSanPham, d.TenSanPhamKhiThue AS TenSanPham,
                       SUM(d.SoLuong) AS LuotThue,
                       SUM(d.TienThue) AS TongTienThue
                FROM dbo.ChiTietDonThue d
                JOIN dbo.DonThue o ON o.MaDonThue = d.MaDonThue
                WHERE o.TrangThai <> 'DA_HUY'
                GROUP BY d.MaSanPham, d.TenSanPhamKhiThue
                ORDER BY LuotThue DESC, TongTienThue DESC
                """);
        }
        catch
        {
            ViewBag.Stats = new Dictionary<string, object?>();
            ViewBag.TopSanPham = new List<Dictionary<string, object?>>();
        }
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> XuatCsv()
    {
        var rows = await db.Query("""
            SELECT o.MaDonThue, o.TenNguoiNhan, o.SoDienThoaiNhan, o.HinhThucNhan, o.TrangThai, o.NgayDat,
                   COALESCE((SELECT SUM(d.TienThue) FROM dbo.ChiTietDonThue d WHERE d.MaDonThue = o.MaDonThue), 0) AS TienThue,
                   COALESCE((SELECT SUM(d.TienCoc) FROM dbo.ChiTietDonThue d WHERE d.MaDonThue = o.MaDonThue), 0) AS TienCoc
            FROM dbo.DonThue o
            ORDER BY o.MaDonThue DESC
            """);

        var sb = new StringBuilder();
        sb.AppendLine("MaDonThue,TenNguoiNhan,SoDienThoai,HinhThucNhan,TrangThai,NgayDat,TienThue,TienCoc");
        foreach (var r in rows)
        {
            var ngay = r["NgayDat"] is DateTime d ? d.AddHours(7).ToString("yyyy-MM-dd HH:mm") : "";
            var ten = (Convert.ToString(r["TenNguoiNhan"]) ?? "").Replace("\"", "\"\"");
            sb.AppendLine($"{r["MaDonThue"]},\"{ten}\",{r["SoDienThoaiNhan"]},{r["HinhThucNhan"]},{r["TrangThai"]},{ngay},{r["TienThue"]},{r["TienCoc"]}");
        }

        var bom = new byte[] { 0xEF, 0xBB, 0xBF };
        var data = Encoding.UTF8.GetBytes(sb.ToString());
        return File(bom.Concat(data).ToArray(), "text/csv; charset=utf-8", $"BaoCaoDonThue_{DateTime.Now:yyyyMMdd}.csv");
    }
}
