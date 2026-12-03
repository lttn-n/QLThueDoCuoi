using QLThueDoCuoi.Repositories;
namespace QLThueDoCuoi.Services;
public sealed class ThanhToanNhanVienService(KhoTrangPhucService kho){
 public Task<int> Record(int id,string loai,decimal tien,string pt,string? thamChieu){
 if(!new[]{"THU_COC","HOAN_COC","THU_THUE","HOAN_THUE","THU_PHUPHI","HOAN_PHUPHI"}.Contains(loai)||!new[]{"TIENMAT","CHUYENKHOAN"}.Contains(pt)||tien<=0||tien>9999999999999999m||decimal.Round(tien,2)!=tien||(thamChieu?.Length??0)>150)throw new InvalidOperationException("Thông tin giao dịch không hợp lệ.");
 if(pt=="CHUYENKHOAN" && string.IsNullOrWhiteSpace(thamChieu))throw new InvalidOperationException("Nhập mã tham chiếu chuyển khoản.");
 return kho.ThucHienTrongKhoaKhoAsync<int>(async(c,t,ct)=>{
 await KiemTraHanMuc(c,t,id,loai,tien);
 return await NhanVienDb.Execute(c,t,@"INSERT dbo.ThanhToan(MaDonThue,LoaiGiaoDich,SoTien,PhuongThuc,TrangThai,MaThamChieu,ThoiDiemHoanTat) VALUES(@id,@loai,@tien,@pt,'THANH_CONG',@ref,SYSUTCDATETIME())",("@id",id),("@loai",loai),("@tien",tien),("@pt",pt),("@ref",string.IsNullOrWhiteSpace(thamChieu)?null:thamChieu.Trim()));
 });}

 private static async Task KiemTraHanMuc(System.Data.Common.DbConnection c,System.Data.Common.DbTransaction t,
     int id,string loai,decimal tien)
 {
 var r=await NhanVienDb.Rows(c,t,@"SELECT o.TrangThai,COALESCE(SUM(d.TienCoc),0) AS Coc,CASE WHEN COALESCE(SUM(d.TienThue),0)+o.PhiGiaoNhan-o.SoTienGiam>0 THEN COALESCE(SUM(d.TienThue),0)+o.PhiGiaoNhan-o.SoTienGiam ELSE 0 END AS Thue,COALESCE(SUM(d.PhiTraTre+d.PhiHuHong),0) AS PhuPhi FROM dbo.DonThue o WITH(UPDLOCK,HOLDLOCK) LEFT JOIN dbo.ChiTietDonThue d ON d.MaDonThue=o.MaDonThue WHERE o.MaDonThue=@id GROUP BY o.TrangThai,o.PhiGiaoNhan,o.SoTienGiam",("@id",id));
 if(r.Count!=1)throw new InvalidOperationException("Không tìm thấy đơn.");var tt=Convert.ToString(r[0]["TrangThai"]);var suffix=loai.Substring(loai.IndexOf('_')+1);var refund=loai.StartsWith("HOAN_");var cap=Convert.ToDecimal(r[0][suffix=="COC"?"Coc":suffix=="THUE"?"Thue":"PhuPhi"]);
 if(!refund && (tt=="DA_HUY" || tt=="CHO_XAC_NHAN" || (suffix=="PHUPHI" && tt!="HOAN_TAT")))throw new InvalidOperationException("Đơn chưa phù hợp để thu tiền.");
 if(refund && tt!="DA_HUY" && tt!="HOAN_TAT")throw new InvalidOperationException("Chỉ hoàn tiền khi đơn hoàn tất hoặc đã hủy.");
 var sums=await NhanVienDb.Rows(c,t,@"SELECT COALESCE(SUM(CASE WHEN LoaiGiaoDich=@thu THEN SoTien ELSE -SoTien END),0) AS Net FROM dbo.ThanhToan WITH(UPDLOCK,HOLDLOCK) WHERE MaDonThue=@id AND TrangThai='THANH_CONG' AND LoaiGiaoDich IN (@thu,@hoan)",("@id",id),("@thu","THU_"+suffix),("@hoan","HOAN_"+suffix));var net=Convert.ToDecimal(sums[0]["Net"]);
 if(tien>(refund?net:cap-net))throw new InvalidOperationException("Số tiền vượt hạn mức còn lại.");
 }

 public Task<int> DoiSoat(int maThanhToan,bool duyet) =>
     kho.ThucHienTrongKhoaKhoAsync<int>(async (c,t,ct) =>
     {
         var rows=await NhanVienDb.Rows(c,t,"""
             SELECT MaDonThue,LoaiGiaoDich,SoTien FROM dbo.ThanhToan
             WHERE MaThanhToan=@ma AND TrangThai='CHO_XU_LY' AND PhuongThuc='CHUYENKHOAN'
                 AND LoaiGiaoDich IN ('THU_COC','THU_THUE')
             """,("@ma",maThanhToan));
         if (rows.Count!=1) throw new InvalidOperationException("Giao dịch này đã xử lý hoặc không tồn tại.");
         var p=rows[0];
         if (duyet) await KiemTraHanMuc(c,t,Convert.ToInt32(p["MaDonThue"]),
             Convert.ToString(p["LoaiGiaoDich"])!,Convert.ToDecimal(p["SoTien"]));
         return await NhanVienDb.Execute(c,t,"""
             UPDATE dbo.ThanhToan SET TrangThai=@tt,
                 ThoiDiemHoanTat=CASE WHEN @tt='THANH_CONG' THEN SYSUTCDATETIME() END
             WHERE MaThanhToan=@ma AND TrangThai='CHO_XU_LY'
             """,("@ma",maThanhToan),("@tt",duyet?"THANH_CONG":"THAT_BAI"));
     });
}
