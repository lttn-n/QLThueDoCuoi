namespace QLThueDoCuoi.Repositories;
public sealed class NhanVienRepository(NhanVienDb db){
 public Task<List<Dictionary<string,object?>>> Home()=>db.Query("SELECT (SELECT COUNT(*) FROM dbo.DonThue WHERE TrangThai='CHO_XAC_NHAN') AS DonCho,(SELECT COUNT(*) FROM dbo.DonThue WHERE TrangThai='DANG_THUE') AS DangThue,(SELECT COUNT(*) FROM dbo.BoTrangPhuc WHERE TinhTrang='SAN_SANG') AS SanSang,(SELECT COUNT(*) FROM dbo.LichHenThuDo WHERE TrangThai='CHO_XAC_NHAN') AS HenCho");
 public Task<List<Dictionary<string,object?>>> Kho()=>db.Query("SELECT b.MaBoTrangPhuc,b.MaQuanLy,s.TenSanPham,c.TenChiNhanh,b.TinhTrang,b.GhiChu FROM dbo.BoTrangPhuc b JOIN dbo.SanPham s ON s.MaSanPham=b.MaSanPham JOIN dbo.ChiNhanh c ON c.MaChiNhanh=b.MaChiNhanh ORDER BY b.MaBoTrangPhuc DESC");
 public Task<List<Dictionary<string,object?>>> Hen()=>db.Query("SELECT h.MaLichHen,h.HoTenLienHe,h.SoDienThoaiLienHe,s.TenSanPham,c.TenChiNhanh,DATEADD(hour,7,h.ThoiDiemHen) AS GioHen,h.TrangThai,h.GhiChu FROM dbo.LichHenThuDo h JOIN dbo.SanPham s ON s.MaSanPham=h.MaSanPham JOIN dbo.ChiNhanh c ON c.MaChiNhanh=h.MaChiNhanh ORDER BY h.ThoiDiemHen DESC");
}
