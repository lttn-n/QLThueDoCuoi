namespace QLThueDoCuoi.Repositories;
public sealed class DonThueRepository(NhanVienDb db){
 public Task<List<Dictionary<string,object?>>> List()=>db.Query(@"SELECT o.MaDonThue,o.TenNguoiNhan,o.SoDienThoaiNhan,o.TrangThai,o.NgayDat,COALESCE((SELECT SUM(d.TienThue) FROM dbo.ChiTietDonThue d WHERE d.MaDonThue=o.MaDonThue),0) AS TienThue FROM dbo.DonThue o ORDER BY o.MaDonThue DESC");
 public Task<List<Dictionary<string,object?>>> Details(int id)=>db.Query(@"SELECT d.MaChiTietDonThue,d.TenSanPhamKhiThue,d.KichThuocKhiThue,d.SoLuong,d.NgayNhan,d.NgayTraDuKien,d.TienThue,d.TienCoc,d.TrangThai,d.PhiTraTre,d.PhiHuHong,(SELECT STRING_AGG(CONVERT(nvarchar(max),b.MaQuanLy),', ') FROM dbo.BoTrangPhucTrongDon a JOIN dbo.BoTrangPhuc b ON b.MaBoTrangPhuc=a.MaBoTrangPhuc WHERE a.MaChiTietDonThue=d.MaChiTietDonThue) AS MaBo FROM dbo.ChiTietDonThue d WHERE d.MaDonThue=@id",("@id",id));
 public Task<List<Dictionary<string,object?>>> Header(int id)=>db.Query("SELECT * FROM dbo.DonThue WHERE MaDonThue=@id",("@id",id));
}
