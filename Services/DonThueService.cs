using QLThueDoCuoi.Repositories;
namespace QLThueDoCuoi.Services;
public sealed class DonThueService(KhoTrangPhucService kho){
 public Task<int> Change(int id,string action,decimal phiHuHong=0,string? ghiChu=null){
 if(phiHuHong<0 || phiHuHong>9999999999999999m || (ghiChu?.Length??0)>1000) throw new InvalidOperationException("Phí hoặc ghi chú không hợp lệ.");
 return kho.ThucHienTrongKhoaKhoAsync<int>(async(c,t,ct)=>{
 var rows=await NhanVienDb.Rows(c,t,"SELECT TrangThai FROM dbo.DonThue WITH(UPDLOCK,HOLDLOCK) WHERE MaDonThue=@id",("@id",id));
 if(rows.Count!=1)throw new InvalidOperationException("Không tìm thấy đơn.");
 var old=Convert.ToString(rows[0]["TrangThai"]); string next;
 var details=await NhanVienDb.Rows(c,t,"SELECT MaChiTietDonThue,TrangThai,SoLuong,(SELECT COUNT(*) FROM dbo.BoTrangPhucTrongDon a WHERE a.MaChiTietDonThue=d.MaChiTietDonThue) AS SoBo FROM dbo.ChiTietDonThue d WHERE MaDonThue=@id",("@id",id));
 if(details.Count==0)throw new InvalidOperationException("Đơn chưa có chi tiết.");
 if(action=="duyet" && old=="CHO_XAC_NHAN"){
 foreach(var d in details){if(Convert.ToString(d["TrangThai"])!="GIU_CHO")throw new InvalidOperationException("Chi tiết không hợp lệ.");if(Convert.ToInt32(d["SoBo"])!=Convert.ToInt32(d["SoLuong"]))await kho.PhanBoDongAsync(c,t,Convert.ToInt32(d["MaChiTietDonThue"]),ct);}
 next="DA_XAC_NHAN";
 }else if(action=="giao" && old=="DA_XAC_NHAN"){
 if(details.Any(d=>Convert.ToString(d["TrangThai"])!="GIU_CHO" || Convert.ToInt32(d["SoBo"])!=Convert.ToInt32(d["SoLuong"])))throw new InvalidOperationException("Đơn chưa phân đủ bộ.");
 var bad=await NhanVienDb.Rows(c,t,@"SELECT TOP 1 b.MaBoTrangPhuc FROM dbo.BoTrangPhuc b JOIN dbo.BoTrangPhucTrongDon a ON a.MaBoTrangPhuc=b.MaBoTrangPhuc JOIN dbo.ChiTietDonThue d ON d.MaChiTietDonThue=a.MaChiTietDonThue WHERE d.MaDonThue=@id AND (b.TinhTrang<>'SAN_SANG' OR d.NgayNhan>CONVERT(date,DATEADD(hour,7,SYSUTCDATETIME())))",("@id",id));
 if(bad.Count>0)throw new InvalidOperationException("Chưa tới ngày giao hoặc bộ chưa sẵn sàng.");
 await NhanVienDb.Execute(c,t,@"UPDATE b SET TinhTrang='DANG_THUE' FROM dbo.BoTrangPhuc b JOIN dbo.BoTrangPhucTrongDon a ON a.MaBoTrangPhuc=b.MaBoTrangPhuc JOIN dbo.ChiTietDonThue d ON d.MaChiTietDonThue=a.MaChiTietDonThue WHERE d.MaDonThue=@id; UPDATE dbo.ChiTietDonThue SET TrangThai='DA_GIAO',ThoiDiemGiao=SYSUTCDATETIME() WHERE MaDonThue=@id;",("@id",id));next="DANG_THUE";
 }else if(action=="tra" && old=="DANG_THUE"){
 if(details.Any(d=>Convert.ToString(d["TrangThai"])!="DA_GIAO"))throw new InvalidOperationException("Chi tiết chưa giao đầy đủ.");
 await NhanVienDb.Execute(c,t,@"UPDATE b SET TinhTrang='DANG_GIAT' FROM dbo.BoTrangPhuc b JOIN dbo.BoTrangPhucTrongDon a ON a.MaBoTrangPhuc=b.MaBoTrangPhuc JOIN dbo.ChiTietDonThue d ON d.MaChiTietDonThue=a.MaChiTietDonThue WHERE d.MaDonThue=@id; UPDATE dbo.ChiTietDonThue SET TrangThai='DA_TRA',ThoiDiemTra=SYSUTCDATETIME(),TinhTrangKhiTra=@gc,PhiTraTre=CASE WHEN DATEDIFF(day,NgayTraDuKien,CONVERT(date,DATEADD(hour,7,SYSUTCDATETIME())))>0 THEN DATEDIFF(day,NgayTraDuKien,CONVERT(date,DATEADD(hour,7,SYSUTCDATETIME())))*GiaNgayThemKhiThue*SoLuong ELSE 0 END,PhiHuHong=CASE WHEN MaChiTietDonThue=(SELECT MIN(MaChiTietDonThue) FROM dbo.ChiTietDonThue WHERE MaDonThue=@id) THEN @phi ELSE 0 END WHERE MaDonThue=@id;",("@id",id),("@gc",ghiChu),("@phi",phiHuHong));next="HOAN_TAT";
 }else if(action=="huy" && (old=="CHO_XAC_NHAN" || old=="DA_XAC_NHAN")){
 if(details.Any(d=>Convert.ToString(d["TrangThai"])!="GIU_CHO"))throw new InvalidOperationException("Không thể hủy đơn đã giao.");
 await NhanVienDb.Execute(c,t,"UPDATE dbo.ChiTietDonThue SET TrangThai='DA_HUY' WHERE MaDonThue=@id",("@id",id));next="DA_HUY";
 }else throw new InvalidOperationException("Không thể chuyển trạng thái này.");
 return await NhanVienDb.Execute(c,t,"UPDATE dbo.DonThue SET TrangThai=@tt WHERE MaDonThue=@id",("@tt",next),("@id",id));
 });}
}
