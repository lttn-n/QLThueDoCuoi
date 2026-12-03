using QLThueDoCuoi.Repositories;

namespace QLThueDoCuoi.Services;

public sealed class ThanhToanKhachHangService(DiemDb db, KhoTrangPhucService kho)
{
    public Task<List<Dictionary<string,object?>>> LichSu(int tk, int id) => db.Query("""
        SELECT p.LoaiGiaoDich,p.SoTien,p.TrangThai,p.MaThamChieu,p.NgayTao,p.ThoiDiemHoanTat FROM dbo.ThanhToan p
        JOIN dbo.DonThue d ON d.MaDonThue=p.MaDonThue WHERE d.MaTaiKhoan=@tk AND d.MaDonThue=@id
        ORDER BY p.MaThanhToan DESC
        """, DiemDb.P("@tk",tk), DiemDb.P("@id",id));

    public Task<int> BaoChuyenKhoan(int tk, int id, string loai, string? ma)
    {
        ma = ma?.Trim();
        if (loai is not ("THU_THUE" or "THU_COC") || string.IsNullOrEmpty(ma) || ma.Length > 100 ||
            !ma.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '/'))
            throw new InvalidOperationException("Nhập mã giao dịch ngân hàng, tối đa 100 ký tự chữ, số, dấu gạch ngang hoặc gạch chéo.");
        return kho.ThucHienTrongKhoaKhoAsync<int>(async (c,t,ct) =>
        {
            var don = await NhanVienDb.Rows(c,t,"""
                SELECT CASE WHEN @loai='THU_COC' THEN SUM(d.TienCoc)
                    ELSE SUM(d.TienThue)+o.PhiGiaoNhan-o.SoTienGiam END AS CanThu
                FROM dbo.DonThue o JOIN dbo.ChiTietDonThue d ON d.MaDonThue=o.MaDonThue
                WHERE o.MaTaiKhoan=@tk AND o.MaDonThue=@id AND o.PhuongThucThanhToan='CHUYENKHOAN'
                    AND (((o.KenhThanhToan IS NULL OR (o.KenhThanhToan='SEPAY' AND @loai='THU_THUE')) AND o.TrangThai IN ('DA_XAC_NHAN','DANG_THUE'))
                         OR (o.KenhThanhToan IN ('MOMO','MB') AND o.TrangThai IN ('CHO_XAC_NHAN','DA_XAC_NHAN','DANG_THUE')
                             AND SYSUTCDATETIME()<DATEADD(second,1000,o.NgayDat)))
                GROUP BY o.PhiGiaoNhan,o.SoTienGiam
                """,("@tk",tk),("@id",id),("@loai",loai));
            if (don.Count == 0) throw new InvalidOperationException("Đơn đã hết thời gian chuyển khoản hoặc chưa sẵn sàng nhận thanh toán.");
            var payments = await NhanVienDb.Rows(c,t,"""
                SELECT TrangThai,SoTien FROM dbo.ThanhToan WHERE MaDonThue=@id AND LoaiGiaoDich=@loai
                """,("@id",id),("@loai",loai));
            if (payments.Any(p => Equals(p["TrangThai"],"CHO_XU_LY")))
                throw new InvalidOperationException("Khoản này đang chờ nhân viên đối soát.");
            var con = Convert.ToDecimal(don[0]["CanThu"]) - payments.Where(p => Equals(p["TrangThai"],"THANH_CONG"))
                .Sum(p => Convert.ToDecimal(p["SoTien"]));
            if (con <= 0) throw new InvalidOperationException("Khoản này đã thanh toán đủ.");
            return await NhanVienDb.Execute(c,t,"""
                INSERT dbo.ThanhToan(MaDonThue,LoaiGiaoDich,SoTien,PhuongThuc,MaThamChieu)
                VALUES(@id,@loai,@con,'CHUYENKHOAN',@ma)
                """,("@id",id),("@loai",loai),("@con",con),("@ma",ma));
        });
    }
}
