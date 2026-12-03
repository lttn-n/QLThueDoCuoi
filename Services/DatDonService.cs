using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.ViewModels;

namespace QLThueDoCuoi.Services;

// Giỏ thuê -> đơn thuê. Toàn bộ chạy trong khóa kho: kiểm tra lại giá/ngày, phân bộ thật, áp mã ưu đãi, ghi đơn, dọn giỏ.
public sealed class DatDonService(KhoTrangPhucService kho, KhuyenMaiService khuyenMai, GioThueRepository gio)
{
    static void GanNgay(IEnumerable<DongGioViewModel> dong, IEnumerable<DongGioInput> ngay)
    {
        var m = ngay.GroupBy(n => n.MaChiTiet).ToDictionary(g => g.Key, g => g.First());
        foreach (var d in dong)
            if (m.TryGetValue(d.MaChiTiet, out var n)) { d.NgayNhan = n.NgayNhan; d.NgayTra = n.NgayTra; }
    }

    // Kiểm tra mã ưu đãi theo ngày thuê khách đang chọn trên form (để hiện số tiền giảm ngay).
    public async Task<(bool HopLe, decimal SoTienGiam, decimal TienThue, string ThongBao)> KiemTraMaAsync(int tk, DatDonInput vao)
    {
        var dong = await gio.LayGioAsync(tk);
        if (vao.Chon.Count > 0) dong = dong.Where(d => vao.Chon.Contains(d.MaChiTiet)).ToList();
        GanNgay(dong, vao.Ngay);
        var thue = dong.Sum(d => d.TienThue);
        var (ok, giam, tb) = await khuyenMai.KiemTraMa(vao.MaUuDai, thue);
        return (ok, giam, thue, tb);
    }

    // "Thực hiện giao dịch khác": huỷ đơn SePay chưa có đồng nào, trả các món về giỏ để khách đặt lại từ form xác nhận.
    public Task<IReadOnlyList<int>> HuyDeDatLaiAsync(int tk, int maDon) =>
        kho.ThucHienTrongKhoaKhoAsync<IReadOnlyList<int>>(async (c, t, ct) =>
        {
            var don = (await NhanVienDb.Rows(c, t, """
                SELECT d.TrangThai,
                    (SELECT COUNT(*) FROM dbo.ThanhToan p WHERE p.MaDonThue=d.MaDonThue AND p.TrangThai IN ('THANH_CONG','CHO_XU_LY')) AS DaTra
                FROM dbo.DonThue d
                WHERE d.MaDonThue=@id AND d.MaTaiKhoan=@tk AND d.KenhThanhToan='SEPAY'
                """, ("@id", maDon), ("@tk", tk))).SingleOrDefault();
            if (don is null || Convert.ToString(don["TrangThai"]) != "CHO_XAC_NHAN" || Convert.ToInt32(don["DaTra"]) > 0)
                throw new InvalidOperationException("Đơn này đã có thanh toán hoặc đã được xử lý nên không thể đặt lại.");

            var dong = await NhanVienDb.Rows(c, t,
                "SELECT MaSanPham,SoLuong,NgayNhan,NgayTraDuKien FROM dbo.ChiTietDonThue WHERE MaDonThue=@id", ("@id", maDon));
            await NhanVienDb.Execute(c, t, "UPDATE dbo.ChiTietDonThue SET TrangThai='DA_HUY' WHERE MaDonThue=@id", ("@id", maDon));
            await NhanVienDb.Execute(c, t, "UPDATE dbo.DonThue SET TrangThai='DA_HUY' WHERE MaDonThue=@id", ("@id", maDon));

            var maGio = Convert.ToInt32((await NhanVienDb.Rows(c, t,
                "IF NOT EXISTS (SELECT 1 FROM dbo.GioThue WHERE MaTaiKhoan=@tk) INSERT dbo.GioThue(MaTaiKhoan) VALUES (@tk); SELECT MaGioThue AS Ma FROM dbo.GioThue WHERE MaTaiKhoan=@tk",
                ("@tk", tk))).Single()["Ma"]);
            var moi = new List<int>();
            foreach (var d in dong)
            {
                var r = await NhanVienDb.Rows(c, t, """
                    IF NOT EXISTS (SELECT 1 FROM dbo.SanPham WHERE MaSanPham=@sp AND TrangThai=1) SELECT CAST(0 AS int) AS Ma
                    ELSE
                    BEGIN
                        DECLARE @ct int=(SELECT MaChiTietGioThue FROM dbo.ChiTietGioThue
                                         WHERE MaGioThue=@g AND MaSanPham=@sp AND NgayNhan=@n AND NgayTraDuKien=@tr);
                        IF @ct IS NULL
                        BEGIN
                            INSERT dbo.ChiTietGioThue(MaGioThue,MaSanPham,SoLuong,NgayNhan,NgayTraDuKien) VALUES (@g,@sp,@sl,@n,@tr);
                            SET @ct=SCOPE_IDENTITY();
                        END
                        ELSE UPDATE dbo.ChiTietGioThue SET SoLuong=SoLuong+@sl WHERE MaChiTietGioThue=@ct;
                        SELECT @ct AS Ma;
                    END
                    """, ("@g", maGio), ("@sp", d["MaSanPham"]), ("@sl", d["SoLuong"]),
                    ("@n", Convert.ToDateTime(d["NgayNhan"])), ("@tr", Convert.ToDateTime(d["NgayTraDuKien"])));
                var ma = Convert.ToInt32(r.Single()["Ma"]);
                if (ma > 0) moi.Add(ma);
            }
            return (IReadOnlyList<int>)moi;
        });

    // Khách hủy đơn khi cửa hàng chưa giao đồ. Trả lại tồn kho (chi tiết + đơn chuyển DA_HUY) và ghi lý do vào GhiChu.
    public Task HuyDonAsync(int tk, int maDon, string? lyDo) =>
        kho.ThucHienTrongKhoaKhoAsync<bool>(async (c, t, ct) =>
        {
            lyDo = lyDo?.Trim();
            if (string.IsNullOrEmpty(lyDo) || lyDo.Length > 300)
                throw new InvalidOperationException("Vui lòng chọn lý do hủy đơn (tối đa 300 ký tự).");
            var don = (await NhanVienDb.Rows(c, t,
                "SELECT TrangThai FROM dbo.DonThue WHERE MaDonThue=@id AND MaTaiKhoan=@tk", ("@id", maDon), ("@tk", tk))).SingleOrDefault();
            if (don is null) throw new InvalidOperationException("Không tìm thấy đơn thuê.");
            if (Convert.ToString(don["TrangThai"]) is not ("CHO_XAC_NHAN" or "DA_XAC_NHAN"))
                throw new InvalidOperationException("Đơn đã được giao hoặc đã xử lý nên không thể hủy. Vui lòng liên hệ cửa hàng.");
            var daGiao = await NhanVienDb.Rows(c, t,
                "SELECT 1 AS X FROM dbo.ChiTietDonThue WHERE MaDonThue=@id AND TrangThai IN ('DA_GIAO','DA_TRA')", ("@id", maDon));
            if (daGiao.Count > 0) throw new InvalidOperationException("Đơn đã giao một phần nên không thể hủy.");
            await NhanVienDb.Execute(c, t, "UPDATE dbo.ChiTietDonThue SET TrangThai='DA_HUY' WHERE MaDonThue=@id AND TrangThai='GIU_CHO'", ("@id", maDon));
            await NhanVienDb.Execute(c, t,
                "UPDATE dbo.DonThue SET TrangThai='DA_HUY', GhiChu=LEFT(CONCAT(CASE WHEN GhiChu IS NULL OR GhiChu=N'' THEN N'' ELSE GhiChu+N' | ' END,N'Khách hủy đơn: ',@ly),1000) WHERE MaDonThue=@id",
                ("@id", maDon), ("@ly", lyDo));
            return true;
        });

    // Đổi nơi nhận khi đơn còn chờ xác nhận: giao tận nơi -> sửa địa chỉ; nhận tại cửa hàng -> đổi chi nhánh.
    public Task DoiNoiNhanAsync(int tk, int maDon, string? diaChi, int? maChiNhanh) =>
        kho.ThucHienTrongKhoaKhoAsync<bool>(async (c, t, ct) =>
        {
            var don = (await NhanVienDb.Rows(c, t,
                "SELECT TrangThai,HinhThucNhan FROM dbo.DonThue WHERE MaDonThue=@id AND MaTaiKhoan=@tk", ("@id", maDon), ("@tk", tk))).SingleOrDefault();
            if (don is null) throw new InvalidOperationException("Không tìm thấy đơn thuê.");
            if (Convert.ToString(don["TrangThai"]) != "CHO_XAC_NHAN")
                throw new InvalidOperationException("Chỉ đổi được nơi nhận khi đơn đang chờ xác nhận.");
            if (Convert.ToString(don["HinhThucNhan"]) == "GIAOHANG")
            {
                diaChi = diaChi?.Trim();
                if ((diaChi?.Length ?? 0) < 10 || diaChi!.Length > 500)
                    throw new InvalidOperationException("Nhập địa chỉ giao hàng rõ ràng (10 đến 500 ký tự).");
                await NhanVienDb.Execute(c, t, "UPDATE dbo.DonThue SET DiaChiNhan=@d WHERE MaDonThue=@id", ("@d", diaChi), ("@id", maDon));
            }
            else
            {
                var ok = maChiNhanh is not null && (await NhanVienDb.Rows(c, t,
                    "SELECT MaChiNhanh FROM dbo.ChiNhanh WHERE MaChiNhanh=@cn AND TrangThai=1", ("@cn", maChiNhanh))).Count > 0;
                if (!ok) throw new InvalidOperationException("Chọn chi nhánh đang hoạt động.");
                await NhanVienDb.Execute(c, t, "UPDATE dbo.DonThue SET MaChiNhanhNhan=@cn WHERE MaDonThue=@id", ("@cn", maChiNhanh), ("@id", maDon));
            }
            return true;
        });

    public Task<int> TaoAsync(int tk, DatDonInput vao, CancellationToken token) =>
        kho.ThucHienTrongKhoaKhoAsync<int>(async (c, t, ct) =>
        {
            if (vao.HinhThucNhan is not ("CUAHANG" or "GIAOHANG") ||
                vao.PhuongThucThanhToan is not ("TIENMAT" or "CHUYENKHOAN"))
                throw new InvalidOperationException("Hình thức nhận hoặc thanh toán chưa hợp lệ.");
            var sdt = DatDonInput.ChuanHoaSdt(vao.SoDienThoaiNhan)
                ?? throw new InvalidOperationException("Số điện thoại chưa đúng (ví dụ 0912345678).");
            bool giao = vao.HinhThucNhan == "GIAOHANG";
            if (giao && (vao.DiaChiNhan?.Trim().Length ?? 0) < 10)
                throw new InvalidOperationException("Nhập địa chỉ giao hàng rõ ràng (tối thiểu 10 ký tự).");
            if (!giao && (await NhanVienDb.Rows(c,t,
                "SELECT MaChiNhanh FROM dbo.ChiNhanh WITH (HOLDLOCK) WHERE MaChiNhanh=@cn AND TrangThai=1",
                ("@cn",vao.MaChiNhanhNhan))).Count == 0)
                throw new InvalidOperationException("Chọn chi nhánh đang hoạt động.");

            var dong = await GioThueRepository.DocDongAsync(c,t,tk);
            var chon = vao.Chon.ToHashSet();
            if (chon.Count == 0) throw new InvalidOperationException("Hãy tích chọn ít nhất một sản phẩm trong giỏ để đặt thuê.");
            dong = dong.Where(d => chon.Contains(d.MaChiTiet)).ToList();   // chỉ đặt các món đã tích
            if (dong.Count == 0 || vao.PhienBan != DatDonInput.DauGio(dong))
                throw new InvalidOperationException("Giỏ hoặc giá đã thay đổi. Vui lòng kiểm tra lại.");
            if (dong.Count != vao.Ngay.Count || !dong.Select(d => d.MaChiTiet).ToHashSet().SetEquals(vao.Ngay.Select(n => n.MaChiTiet)))
                throw new InvalidOperationException("Danh sách sản phẩm đã thay đổi.");
            if (vao.PhuongThucThanhToan == "CHUYENKHOAN" && vao.Kenh is not ("MOMO" or "MB" or "SEPAY"))
                throw new InvalidOperationException("Chọn MoMo hoặc MB Bank.");
            GanNgay(dong, vao.Ngay);
            var homNay = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
            if (dong.Any(d => d.NgungThue || d.SoLuong is < 1 or > 10 || d.NgayNhan == null ||
                d.NgayNhan < homNay || d.SoNgay is null or <= 0 || d.SoNgay > d.SoNgayToiDa))
                throw new InvalidOperationException("Kiểm tra lại ngày thuê (không ở quá khứ, ngày trả sau ngày nhận, không vượt thời gian thuê tối đa), số lượng và trạng thái sản phẩm.");

            // Mã ưu đãi: giảm trên tiền thuê, kiểm tra lại trong khóa kho
            decimal giam = 0; int? maKm = null;
            if (!string.IsNullOrWhiteSpace(vao.MaUuDai))
            {
                var ma = vao.MaUuDai.Trim();
                var (ok, soGiam, tb) = await khuyenMai.KiemTraMa(ma, dong.Sum(d => d.TienThue));
                if (!ok) throw new InvalidOperationException(tb);
                var km = await NhanVienDb.Rows(c,t,"SELECT MaKhuyenMai FROM dbo.KhuyenMai WHERE MaUuDai=@ma",("@ma",ma));
                if (km.Count == 0) throw new InvalidOperationException("Mã ưu đãi không tồn tại.");
                giam = soGiam; maKm = Convert.ToInt32(km[0]["MaKhuyenMai"]);
            }

            using var don = NhanVienDb.Cmd(c,t,"""
                INSERT dbo.DonThue(MaTaiKhoan,TenNguoiNhan,SoDienThoaiNhan,HinhThucNhan,
                    MaChiNhanhNhan,DiaChiNhan,PhuongThucThanhToan,GhiChu,KenhThanhToan,MaKhuyenMai,SoTienGiam)
                OUTPUT INSERTED.MaDonThue VALUES(@tk,@ten,@sdt,@ht,@cn,@dc,@pt,@gc,@kenh,@km,@giam)
                """,("@tk",tk),("@ten",vao.TenNguoiNhan.Trim()),("@sdt",sdt),
                ("@ht",vao.HinhThucNhan),("@cn",giao ? null : vao.MaChiNhanhNhan),
                ("@dc",giao ? vao.DiaChiNhan?.Trim() : null),("@pt",vao.PhuongThucThanhToan),
                ("@gc",string.IsNullOrWhiteSpace(vao.GhiChu) ? null : vao.GhiChu.Trim()),
                ("@kenh",vao.PhuongThucThanhToan=="CHUYENKHOAN" ? vao.Kenh : null),("@km",maKm),("@giam",giam));
            var id = Convert.ToInt32(await don.ExecuteScalarAsync(ct));
            foreach (var d in dong)
            {
                using var detail = NhanVienDb.Cmd(c,t,"""
                    INSERT dbo.ChiTietDonThue(MaDonThue,MaSanPham,SoLuong,TenSanPhamKhiThue,KichThuocKhiThue,
                        MauSacKhiThue,NgayNhan,NgayTraDuKien,SoNgayVeSinhKhiThue,GiaGoiKhiThue,
                        SoNgayTrongGoiKhiThue,GiaNgayThemKhiThue,TienThue,TienCoc)
                    OUTPUT INSERTED.MaChiTietDonThue
                    SELECT @id,MaSanPham,@sl,TenSanPham,KichThuoc,MauSac,@tu,@den,SoNgayVeSinh,@gia,
                        SoNgayThueTrongGoi,GiaThueMoiNgayThem,@thue,@coc FROM dbo.SanPham WHERE MaSanPham=@sp
                    """,("@id",id),("@sp",d.MaSanPham),("@sl",d.SoLuong),("@gia",d.GiaGoi),
                    ("@tu",d.NgayNhan!.Value.ToDateTime(TimeOnly.MinValue)),("@den",d.NgayTra!.Value.ToDateTime(TimeOnly.MinValue)),
                    ("@thue",d.TienThue),("@coc",d.TongCoc));
                var chiTiet = Convert.ToInt32(await detail.ExecuteScalarAsync(ct));
                await kho.PhanBoDongAsync(c,t,chiTiet,ct);
            }
            foreach (var d in dong)   // chỉ dọn các dòng đã đặt, món chưa tích vẫn ở lại giỏ
                await NhanVienDb.Execute(c,t,"""
                    DELETE d FROM dbo.ChiTietGioThue d JOIN dbo.GioThue g ON g.MaGioThue=d.MaGioThue
                    WHERE g.MaTaiKhoan=@tk AND d.MaChiTietGioThue=@ct
                    """,("@tk",tk),("@ct",d.MaChiTiet));
            return id;
        }, token);
}
