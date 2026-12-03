using QLThueDoCuoi.Repositories;
namespace QLThueDoCuoi.Services;
// Chi doc don cua khach; KHONG can thiep DonThueRepository/DonThueService cua nhan vien.
public sealed class DonThueKhachHangService(DiemDb db)
{
 public Task<List<Dictionary<string,object?>>> DanhSach(int tk)=>db.Query(@"SELECT d.MaDonThue,d.NgayDat,d.TrangThai,d.TenNguoiNhan,d.SoDienThoaiNhan,d.HinhThucNhan,
    d.PhuongThucThanhToan,d.KenhThanhToan,d.DiaChiNhan,c.TenChiNhanh,c.DiaChi AS DiaChiChiNhanh,
    COALESCE(SUM(ct.TienThue),0) AS TienThue,COALESCE(SUM(ct.TienCoc),0) AS TienCoc,COALESCE(SUM(ct.SoLuong),0) AS TongSoLuong,
    d.SoTienGiam,d.PhiGiaoNhan,
    (SELECT COALESCE(SUM(p.SoTien),0) FROM dbo.ThanhToan p WHERE p.MaDonThue=d.MaDonThue AND p.LoaiGiaoDich='THU_COC' AND p.TrangThai='THANH_CONG') AS DaCoc
    FROM dbo.DonThue d LEFT JOIN dbo.ChiTietDonThue ct ON ct.MaDonThue=d.MaDonThue
    LEFT JOIN dbo.ChiNhanh c ON c.MaChiNhanh=d.MaChiNhanhNhan
    WHERE d.MaTaiKhoan=@tk GROUP BY d.MaDonThue,d.NgayDat,d.TrangThai,d.TenNguoiNhan,d.SoDienThoaiNhan,d.HinhThucNhan,
    d.PhuongThucThanhToan,d.KenhThanhToan,d.DiaChiNhan,c.TenChiNhanh,c.DiaChi,d.SoTienGiam,d.PhiGiaoNhan ORDER BY d.NgayDat DESC",DiemDb.P("@tk",tk));

 // Sản phẩm của mọi đơn khách đã đặt (gom theo mã đơn) để hiện ngay trong danh sách.
 public async Task<Dictionary<int,List<Dictionary<string,object?>>>> SanPhamTheoDon(int tk){
    var rows=await db.Query(@"SELECT ct.MaDonThue,ct.TenSanPhamKhiThue,ct.KichThuocKhiThue,ct.MauSacKhiThue,ct.NgayNhan,ct.NgayTraDuKien,
        ct.SoLuong,ct.TienThue,ct.TienCoc,ct.TrangThai,s.DuongDanAnh
        FROM dbo.ChiTietDonThue ct JOIN dbo.DonThue d ON d.MaDonThue=ct.MaDonThue
        LEFT JOIN dbo.SanPham s ON s.MaSanPham=ct.MaSanPham
        WHERE d.MaTaiKhoan=@tk ORDER BY ct.MaChiTietDonThue",DiemDb.P("@tk",tk));
    return rows.GroupBy(r=>Convert.ToInt32(r["MaDonThue"])).ToDictionary(g=>g.Key,g=>g.ToList());
 }
 public async Task<(Dictionary<string,object?>? Don,List<Dictionary<string,object?>> ChiTiet)> ChiTiet(int tk,int id){
    var orders=await db.Query(@"SELECT d.*, c.TenChiNhanh, c.DiaChi AS DiaChiChiNhanh FROM dbo.DonThue d
         LEFT JOIN dbo.ChiNhanh c ON c.MaChiNhanh=d.MaChiNhanhNhan
         WHERE d.MaDonThue=@id AND d.MaTaiKhoan=@tk",DiemDb.P("@id",id),DiemDb.P("@tk",tk));
    if(orders.Count==0)return(null,[]);
    var items=await db.Query(@"SELECT ct.TenSanPhamKhiThue,ct.KichThuocKhiThue,ct.MauSacKhiThue,
        ct.NgayNhan,ct.NgayTraDuKien,ct.SoLuong,ct.TienThue,ct.TienCoc,ct.TrangThai,
        s.DuongDanAnh,ct.PhiTraTre,ct.PhiHuHong
        FROM dbo.ChiTietDonThue ct LEFT JOIN dbo.SanPham s ON s.MaSanPham=ct.MaSanPham
        WHERE ct.MaDonThue=@id ORDER BY ct.MaChiTietDonThue",DiemDb.P("@id",id));
    return (orders[0],items);
 }
}
