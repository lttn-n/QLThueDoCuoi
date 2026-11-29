namespace QLThueDoCuoi.Repositories;
public sealed class ThanhToanRepository(NhanVienDb db){
 public Task<List<Dictionary<string,object?>>> List()=>db.Query("SELECT p.MaThanhToan,p.MaDonThue,o.TenNguoiNhan,p.LoaiGiaoDich,p.SoTien,p.PhuongThuc,p.TrangThai,p.MaThamChieu FROM dbo.ThanhToan p JOIN dbo.DonThue o ON o.MaDonThue=p.MaDonThue ORDER BY p.MaThanhToan DESC");
 public Task<List<Dictionary<string,object?>>> Orders()=>db.Query(@"SELECT o.MaDonThue,o.TenNguoiNhan,o.TrangThai,COALESCE(SUM(d.TienCoc),0) AS Coc,CASE WHEN COALESCE(SUM(d.TienThue),0)+o.PhiGiaoNhan-o.SoTienGiam>0 THEN COALESCE(SUM(d.TienThue),0)+o.PhiGiaoNhan-o.SoTienGiam ELSE 0 END AS Thue,COALESCE(SUM(d.PhiTraTre+d.PhiHuHong),0) AS PhuPhi FROM dbo.DonThue o LEFT JOIN dbo.ChiTietDonThue d ON d.MaDonThue=o.MaDonThue GROUP BY o.MaDonThue,o.TenNguoiNhan,o.TrangThai,o.PhiGiaoNhan,o.SoTienGiam ORDER BY o.MaDonThue DESC");
}
