using QLThueDoCuoi.Repositories;

namespace QLThueDoCuoi.Services;

public sealed class VanChuyenService(
    NhanVienDb db,
    DonThueService donThueService,
    EmailThongBaoService emailService)
{
    public async Task<int> BatDauGiaoAsync(int maDonThue, int maShipper, string? ghiChu = null)
    {
        await using var c = db.OpenConnection();
        await c.OpenAsync();
        var rows = await NhanVienDb.Rows(c, null,
            "SELECT TrangThai, HinhThucNhan, TenNguoiNhan, SoDienThoaiNhan, DiaChiNhan FROM dbo.DonThue WHERE MaDonThue = @id",
            ("@id", maDonThue));
        if (rows.Count != 1) throw new InvalidOperationException("Không tìm thấy đơn thuê.");

        var don = rows[0];
        if (!string.Equals(Convert.ToString(don["TrangThai"]), "DA_XAC_NHAN", StringComparison.Ordinal))
            throw new InvalidOperationException("Chỉ đơn ở trạng thái Đã xác nhận mới có thể nhận giao.");
        if (!string.Equals(Convert.ToString(don["HinhThucNhan"]), "GIAOHANG", StringComparison.Ordinal))
            throw new InvalidOperationException("Đơn này khách chọn nhận tại cửa hàng.");

        var dangChay = await NhanVienDb.Rows(c, null,
            "SELECT TOP 1 MaVanChuyen FROM dbo.VanChuyenDon WHERE MaDonThue = @id AND LoaiNhiemVu = 'GIAO_HANG' AND TrangThai = 'DANG_THUC_HIEN'",
            ("@id", maDonThue));
        if (dangChay.Count > 0)
            throw new InvalidOperationException("Đơn này đang có lượt giao hàng chưa kết thúc.");

        var choXuLy = await NhanVienDb.Rows(c, null,
            "SELECT TOP 1 MaVanChuyen FROM dbo.VanChuyenDon WHERE MaDonThue = @id AND LoaiNhiemVu = 'GIAO_HANG' AND TrangThai = 'CHO_XU_LY' ORDER BY MaVanChuyen DESC",
            ("@id", maDonThue));

        int maVc;
        if (choXuLy.Count > 0)
        {
            maVc = Convert.ToInt32(choXuLy[0]["MaVanChuyen"]);
            await NhanVienDb.Execute(c, null, """
                UPDATE dbo.VanChuyenDon
                SET MaTaiKhoanVanChuyen = @shipper,
                    TrangThai = 'DANG_THUC_HIEN',
                    ThoiDiemBatDau = SYSUTCDATETIME(),
                    GhiChu = COALESCE(@gc, GhiChu)
                WHERE MaVanChuyen = @id
                """, ("@id", maVc), ("@shipper", maShipper), ("@gc", ChuanHoa(ghiChu, 1000)));
        }
        else
        {
            var idObj = await NhanVienDb.Rows(c, null, """
                INSERT dbo.VanChuyenDon(MaDonThue, MaTaiKhoanVanChuyen, LoaiNhiemVu, TrangThai, DiaChi, TenNguoiLienHe, SoDienThoaiLienHe, ThoiDiemBatDau, GhiChu)
                OUTPUT INSERTED.MaVanChuyen
                VALUES (@don, @shipper, 'GIAO_HANG', 'DANG_THUC_HIEN', @dc, @ten, @sdt, SYSUTCDATETIME(), @gc)
                """,
                ("@don", maDonThue),
                ("@shipper", maShipper),
                ("@dc", don["DiaChiNhan"]),
                ("@ten", don["TenNguoiNhan"]),
                ("@sdt", don["SoDienThoaiNhan"]),
                ("@gc", ChuanHoa(ghiChu, 1000)));
            maVc = Convert.ToInt32(idObj[0]["MaVanChuyen"]);
        }

        await ThemLoTrinhInternalAsync(c, maVc, "Đang lấy hàng tại kho", "Kho cửa hàng Dragneel", ChuanHoa(ghiChu, 500) ?? "Nhân viên vận chuyển đã tiếp nhận và lấy hàng đi giao");
        return maVc;
    }

    public async Task CapNhatLoTrinhAsync(int maVanChuyen, int maShipper, string cotMoc, string viTri, string? ghiChu = null)
    {
        var moc = ChuanHoa(cotMoc, 100) ?? throw new InvalidOperationException("Vui lòng chọn cột mốc lộ trình.");
        var vt = ChuanHoa(viTri, 300) ?? throw new InvalidOperationException("Vui lòng nhập vị trí hiện tại.");

        var vc = await LayNhiemVuAsync(maVanChuyen, "GIAO_HANG", "DANG_THUC_HIEN");
        var maDon = Convert.ToInt32(vc["MaDonThue"]);

        await using var c = db.OpenConnection();
        await c.OpenAsync();
        await NhanVienDb.Execute(c, null,
            "UPDATE dbo.VanChuyenDon SET MaTaiKhoanVanChuyen = COALESCE(MaTaiKhoanVanChuyen, @shipper) WHERE MaVanChuyen = @id",
            ("@id", maVanChuyen), ("@shipper", maShipper));
        await ThemLoTrinhInternalAsync(c, maVanChuyen, moc, vt, ChuanHoa(ghiChu, 500));

        if (string.Equals(moc, "Sắp đến nơi giao", StringComparison.OrdinalIgnoreCase))
        {
            var donRows = await NhanVienDb.Rows(c, null,
                "SELECT MaTaiKhoan, TenNguoiNhan, DiaChiNhan FROM dbo.DonThue WHERE MaDonThue = @id",
                ("@id", maDon));
            if (donRows.Count == 1)
            {
                var maTk = Convert.ToInt32(donRows[0]["MaTaiKhoan"]);
                var tieuDe = $"[Dragneel] Đơn #{maDon} sắp giao đến nơi!";
                var noiDung = $"Xin chào {donRows[0]["TenNguoiNhan"]},\n"
                            + $"Nhân viên vận chuyển Dragneel đang ở vị trí: {vt} và sắp giao đơn hàng #{maDon} đến địa chỉ {donRows[0]["DiaChiNhan"]}.\n"
                            + "Vui lòng giữ liên lạc để nhận trang phục cưới nhé!";
                await emailService.GuiChoTaiKhoanAsync(maTk, "SAP_DEN_NOI", tieuDe, noiDung, maDonThue: maDon);
            }
        }
    }

    public async Task HoanThanhGiaoAsync(int maVanChuyen, int maShipper, string? tinhTrangHang = null, string? ghiChu = null, string? anhXacNhan = null)
    {
        var vc = await LayNhiemVuAsync(maVanChuyen, "GIAO_HANG", "DANG_THUC_HIEN");
        var maDon = Convert.ToInt32(vc["MaDonThue"]);

        await donThueService.Change(maDon, "giao", 0, ChuanHoa(ghiChu, 1000));

        await using var c = db.OpenConnection();
        await c.OpenAsync();
        await NhanVienDb.Execute(c, null, """
            UPDATE dbo.VanChuyenDon
            SET TrangThai = 'HOAN_THANH',
                MaTaiKhoanVanChuyen = COALESCE(MaTaiKhoanVanChuyen, @shipper),
                ThoiDiemHoanThanh = SYSUTCDATETIME(),
                TinhTrangHang = COALESCE(@tt, TinhTrangHang),
                GhiChu = COALESCE(@gc, GhiChu),
                AnhXacNhan = COALESCE(@anh, AnhXacNhan)
            WHERE MaVanChuyen = @id
            """,
            ("@id", maVanChuyen),
            ("@shipper", maShipper),
            ("@tt", ChuanHoa(tinhTrangHang, 500)),
            ("@gc", ChuanHoa(ghiChu, 1000)),
            ("@anh", ChuanHoa(anhXacNhan, 500)));

        await ThemLoTrinhInternalAsync(
            c,
            maVanChuyen,
            "Đã giao thành công",
            Convert.ToString(vc["DiaChi"]) ?? "Địa chỉ khách hàng",
            ChuanHoa(ghiChu, 500) ?? "Khách hàng đã nhận đơn và hoàn tất xác nhận giao hàng");

        var donRows = await NhanVienDb.Rows(c, null,
            "SELECT MaTaiKhoan, TenNguoiNhan FROM dbo.DonThue WHERE MaDonThue = @id",
            ("@id", maDon));
        if (donRows.Count == 1)
        {
            var maTk = Convert.ToInt32(donRows[0]["MaTaiKhoan"]);
            var tieuDe = $"[Dragneel] Giao thành công đơn #{maDon}";
            var noiDung = $"Xin chào {donRows[0]["TenNguoiNhan"]},\n"
                        + $"Đơn thuê #{maDon} của bạn đã được giao thành công và xác nhận bởi bộ phận vận chuyển Dragneel.\n"
                        + "Chúc bạn có một ngày trọng đại thật trọn vẹn!";
            await emailService.GuiChoTaiKhoanAsync(maTk, "DA_NHAN_DON", tieuDe, noiDung, maDonThue: maDon);
        }
    }

    public async Task BaoGiaoThatBaiAsync(int maVanChuyen, int maShipper, string lyDo)
    {
        var lyDoSach = ChuanHoa(lyDo, 500) ?? throw new InvalidOperationException("Vui lòng nhập lý do giao thất bại.");
        var vc = await LayNhiemVuAsync(maVanChuyen, "GIAO_HANG", "DANG_THUC_HIEN");

        await using var c = db.OpenConnection();
        await c.OpenAsync();
        await NhanVienDb.Execute(c, null, """
            UPDATE dbo.VanChuyenDon
            SET TrangThai = 'THAT_BAI',
                MaTaiKhoanVanChuyen = COALESCE(MaTaiKhoanVanChuyen, @shipper),
                ThoiDiemHoanThanh = SYSUTCDATETIME(),
                LyDoThatBai = @lyDo
            WHERE MaVanChuyen = @id
            """,
            ("@id", maVanChuyen),
            ("@shipper", maShipper),
            ("@lyDo", lyDoSach));

        await ThemLoTrinhInternalAsync(c, maVanChuyen, "Giao thất bại", Convert.ToString(vc["DiaChi"]) ?? "—", lyDoSach);
    }

    public async Task<int> BatDauThuHoiAsync(int maDonThue, int maShipper, DateTime? ngayHen, string? ghiChu)
    {
        if (!ngayHen.HasValue)
            throw new InvalidOperationException("Vui lòng chọn ngày giờ hẹn khách trước khi yêu cầu thu hồi.");
        var gc = ChuanHoa(ghiChu, 1000) ?? throw new InvalidOperationException("Vui lòng nhập ghi chú thông báo hẹn khách thu hồi.");

        await using var c = db.OpenConnection();
        await c.OpenAsync();
        var rows = await NhanVienDb.Rows(c, null, """
            SELECT o.MaTaiKhoan, o.TrangThai, o.HinhThucNhan, o.TenNguoiNhan, o.SoDienThoaiNhan, COALESCE(o.DiaChiNhan, cn.DiaChi) AS DiaChi
            FROM dbo.DonThue o
            LEFT JOIN dbo.ChiNhanh cn ON cn.MaChiNhanh = o.MaChiNhanhNhan
            WHERE o.MaDonThue = @id
            """, ("@id", maDonThue));
        if (rows.Count != 1) throw new InvalidOperationException("Không tìm thấy đơn thuê.");

        var don = rows[0];
        if (!string.Equals(Convert.ToString(don["HinhThucNhan"]), "GIAOHANG", StringComparison.Ordinal))
            throw new InvalidOperationException("Đơn nhận tại cửa hàng không cần bộ phận vận chuyển thu hồi.");
        if (!string.Equals(Convert.ToString(don["TrangThai"]), "DANG_THUE", StringComparison.Ordinal))
            throw new InvalidOperationException("Chỉ đơn Đang thuê mới có thể tạo lượt thu hồi trả hàng.");

        var dangChay = await NhanVienDb.Rows(c, null,
            "SELECT TOP 1 MaVanChuyen FROM dbo.VanChuyenDon WHERE MaDonThue = @id AND LoaiNhiemVu = 'THU_HOI' AND TrangThai = 'DANG_THUC_HIEN'",
            ("@id", maDonThue));
        if (dangChay.Count > 0)
            throw new InvalidOperationException("Đơn này đang có lượt thu hồi chưa kết thúc.");

        var ngayHenUtc = ngayHen.Value.AddHours(-7);
        var idObj = await NhanVienDb.Rows(c, null, """
            INSERT dbo.VanChuyenDon(MaDonThue, MaTaiKhoanVanChuyen, LoaiNhiemVu, TrangThai, DiaChi, TenNguoiLienHe, SoDienThoaiLienHe, NgayHen, ThoiDiemBatDau, GhiChu)
            OUTPUT INSERTED.MaVanChuyen
            VALUES (@don, @shipper, 'THU_HOI', 'DANG_THUC_HIEN', @dc, @ten, @sdt, @hen, SYSUTCDATETIME(), @gc)
            """,
            ("@don", maDonThue),
            ("@shipper", maShipper),
            ("@dc", don["DiaChi"]),
            ("@ten", don["TenNguoiNhan"]),
            ("@sdt", don["SoDienThoaiNhan"]),
            ("@hen", ngayHenUtc),
            ("@gc", gc));
        var maVc = Convert.ToInt32(idObj[0]["MaVanChuyen"]);
        var henStr = ngayHen.Value.ToString("dd/MM/yyyy HH:mm");
        await ThemLoTrinhInternalAsync(c, maVc, "Hẹn thu hồi đồ", Convert.ToString(don["DiaChi"]) ?? "Địa chỉ khách hàng", $"Hẹn lúc {henStr} · {gc}");

        var maTk = Convert.ToInt32(don["MaTaiKhoan"]);
        await emailService.GuiChoTaiKhoanAsync(
            maTk,
            "HEN_THU_HOI",
            $"[Dragneel] Lịch hẹn thu hồi đơn #{maDonThue} lúc {henStr}",
            $"Xin chào {don["TenNguoiNhan"]},\nBộ phận vận chuyển Dragneel đã lên lịch thu hồi trang phục đơn #{maDonThue} vào lúc {henStr}.\nGhi chú: {gc}",
            maDonThue: maDonThue);

        return maVc;
    }

    public async Task HoanThanhThuHoiAsync(int maVanChuyen, int maShipper, decimal phiHuHong, string? tinhTrangHang, string? ghiChu)
    {
        if (phiHuHong < 0) throw new InvalidOperationException("Phí hư hỏng không được âm.");
        var vc = await LayNhiemVuAsync(maVanChuyen, "THU_HOI", "DANG_THUC_HIEN");
        var maDon = Convert.ToInt32(vc["MaDonThue"]);

        var moTaTra = ChuanHoa(tinhTrangHang ?? ghiChu, 1000) ?? "Đã thu hồi qua bộ phận vận chuyển";
        await donThueService.Change(maDon, "tra", phiHuHong, moTaTra);

        await using var c = db.OpenConnection();
        await c.OpenAsync();
        await NhanVienDb.Execute(c, null, """
            UPDATE dbo.VanChuyenDon
            SET TrangThai = 'HOAN_THANH',
                MaTaiKhoanVanChuyen = COALESCE(MaTaiKhoanVanChuyen, @shipper),
                ThoiDiemHoanThanh = SYSUTCDATETIME(),
                TinhTrangHang = @tt,
                GhiChu = COALESCE(@gc, GhiChu)
            WHERE MaVanChuyen = @id
            """,
            ("@id", maVanChuyen),
            ("@shipper", maShipper),
            ("@tt", ChuanHoa(tinhTrangHang, 500) ?? "Nguyên vẹn"),
            ("@gc", ChuanHoa(ghiChu, 1000)));
        await ThemLoTrinhInternalAsync(c, maVanChuyen, "Đã thu hồi về cửa hàng", "Kho cửa hàng Dragneel", moTaTra);
    }

    public async Task<int> KhachYeuCauDoiHangAsync(int maDonThue, int maTaiKhoan, string lyDoDoi)
    {
        var lyDo = ChuanHoa(lyDoDoi, 1000) ?? throw new InvalidOperationException("Vui lòng nhập lý do / yêu cầu đổi hàng.");
        await using var c = db.OpenConnection();
        await c.OpenAsync();
        var rows = await NhanVienDb.Rows(c, null, """
            SELECT o.TrangThai, o.TenNguoiNhan, o.SoDienThoaiNhan, COALESCE(o.DiaChiNhan, cn.DiaChi) AS DiaChi
            FROM dbo.DonThue o
            LEFT JOIN dbo.ChiNhanh cn ON cn.MaChiNhanh = o.MaChiNhanhNhan
            WHERE o.MaDonThue = @id AND o.MaTaiKhoan = @tk
            """, ("@id", maDonThue), ("@tk", maTaiKhoan));
        if (rows.Count != 1) throw new InvalidOperationException("Không tìm thấy đơn thuê của bạn.");
        var don = rows[0];
        if (!string.Equals(Convert.ToString(don["TrangThai"]), "DANG_THUE", StringComparison.Ordinal))
            throw new InvalidOperationException("Chỉ đơn Đang thuê mới có thể gửi yêu cầu đổi hàng.");

        var dangCo = await NhanVienDb.Rows(c, null,
            "SELECT TOP 1 MaVanChuyen FROM dbo.VanChuyenDon WHERE MaDonThue = @id AND LoaiNhiemVu = 'DOI_HANG' AND TrangThai IN ('CHO_DUYET','CHO_XU_LY','DANG_THUC_HIEN','DA_LAY_VE_SHOP','DA_GIAO_LAI')",
            ("@id", maDonThue));
        if (dangCo.Count > 0)
            throw new InvalidOperationException("Đơn này đang có yêu cầu đổi hàng đang được xử lý.");

        var idObj = await NhanVienDb.Rows(c, null, """
            INSERT dbo.VanChuyenDon(MaDonThue, LoaiNhiemVu, TrangThai, DiaChi, TenNguoiLienHe, SoDienThoaiLienHe, GhiChu)
            OUTPUT INSERTED.MaVanChuyen
            VALUES (@don, 'DOI_HANG', 'CHO_DUYET', @dc, @ten, @sdt, @gc)
            """, ("@don", maDonThue), ("@dc", don["DiaChi"]), ("@ten", don["TenNguoiNhan"]), ("@sdt", don["SoDienThoaiNhan"]), ("@gc", lyDo));
        var maVc = Convert.ToInt32(idObj[0]["MaVanChuyen"]);
        await ThemLoTrinhInternalAsync(c, maVc, "Khách yêu cầu đổi hàng", Convert.ToString(don["DiaChi"]) ?? "Địa chỉ khách hàng", lyDo);
        return maVc;
    }

    public async Task NhanVienXuLyDoiHangAsync(int maVanChuyen, string thaoTac, string? ghiChu = null)
    {
        await using var c = db.OpenConnection();
        await c.OpenAsync();
        var rows = await NhanVienDb.Rows(c, null,
            "SELECT v.MaDonThue, v.TrangThai, v.DiaChi, o.MaTaiKhoan, o.TenNguoiNhan FROM dbo.VanChuyenDon v JOIN dbo.DonThue o ON o.MaDonThue = v.MaDonThue WHERE v.MaVanChuyen = @id AND v.LoaiNhiemVu = 'DOI_HANG'",
            ("@id", maVanChuyen));
        if (rows.Count != 1) throw new InvalidOperationException("Không tìm thấy yêu cầu đổi hàng.");
        var maDon = Convert.ToInt32(rows[0]["MaDonThue"]);
        var maTk = Convert.ToInt32(rows[0]["MaTaiKhoan"]);
        var tenKh = Convert.ToString(rows[0]["TenNguoiNhan"]) ?? "Quý khách";
        var tt = Convert.ToString(rows[0]["TrangThai"]);
        var dc = Convert.ToString(rows[0]["DiaChi"]) ?? "Cửa hàng Dragneel";
        var gc = ChuanHoa(ghiChu, 500);

        if (thaoTac == "duyet_doi" && tt == "CHO_DUYET")
        {
            await NhanVienDb.Execute(c, null, "UPDATE dbo.VanChuyenDon SET TrangThai = 'CHO_XU_LY' WHERE MaVanChuyen = @id", ("@id", maVanChuyen));
            await ThemLoTrinhInternalAsync(c, maVanChuyen, "Nhân viên đã duyệt đổi hàng", "Cửa hàng Dragneel", gc ?? "Yêu cầu vận chuyển tới lấy hàng đổi từ khách");
            await emailService.GuiChoTaiKhoanAsync(maTk, "DUYET_DOI_HANG",
                $"[Dragneel] Đã duyệt yêu cầu đổi hàng đơn #{maDon}",
                $"Xin chào {tenKh},\nNhân viên Dragneel đã duyệt yêu cầu đổi hàng cho đơn #{maDon} và đang điều phối vận chuyển tới nhận hàng từ bạn.",
                maDonThue: maDon);
        }
        else if (thaoTac == "giao_hang_moi" && tt == "DA_LAY_VE_SHOP")
        {
            await NhanVienDb.Execute(c, null, "UPDATE dbo.VanChuyenDon SET TrangThai = 'DA_GIAO_LAI' WHERE MaVanChuyen = @id", ("@id", maVanChuyen));
            await ThemLoTrinhInternalAsync(c, maVanChuyen, "Shop đã giao đồ mới cho vận chuyển", "Cửa hàng Dragneel", gc ?? "Vận chuyển đang mang trang phục đổi mới giao lại cho khách");
            await emailService.GuiChoTaiKhoanAsync(maTk, "GIAO_DOI_HANG",
                $"[Dragneel] Trang phục đổi mới đơn #{maDon} đang trên đường giao",
                $"Xin chào {tenKh},\nCửa hàng Dragneel đã bàn giao trang phục đổi mới của đơn #{maDon} cho bộ phận vận chuyển. Hàng sẽ sớm được giao tận tay bạn!",
                maDonThue: maDon);
        }
        else if (thaoTac == "tu_choi_doi" && tt == "CHO_DUYET")
        {
            var lyDo = gc ?? throw new InvalidOperationException("Vui lòng nhập lý do từ chối đổi hàng.");
            await NhanVienDb.Execute(c, null, "UPDATE dbo.VanChuyenDon SET TrangThai = 'DA_HUY', LyDoThatBai = @ld WHERE MaVanChuyen = @id", ("@id", maVanChuyen), ("@ld", lyDo));
            await ThemLoTrinhInternalAsync(c, maVanChuyen, "Từ chối đổi hàng", dc, lyDo);
            await emailService.GuiChoTaiKhoanAsync(maTk, "TU_CHOI_DOI_HANG",
                $"[Dragneel] Phản hồi yêu cầu đổi hàng đơn #{maDon}",
                $"Xin chào {tenKh},\nYêu cầu đổi hàng cho đơn #{maDon} chưa thể thực hiện với lý do: {lyDo}.",
                maDonThue: maDon);
        }
        else
        {
            throw new InvalidOperationException("Không thể thực hiện thao tác đổi hàng ở trạng thái hiện tại.");
        }
    }

    public async Task<int> TaoPhieuDoiHangAsync(int maDonThue, int maShipper, string noiDungDoi, string? diaChi = null)
    {
        var noiDung = ChuanHoa(noiDungDoi, 1000) ?? throw new InvalidOperationException("Vui lòng nhập nội dung cần đổi (size/mẫu/phụ kiện).");

        await using var c = db.OpenConnection();
        await c.OpenAsync();
        var rows = await NhanVienDb.Rows(c, null, """
            SELECT o.TrangThai, o.HinhThucNhan, o.TenNguoiNhan, o.SoDienThoaiNhan, COALESCE(o.DiaChiNhan, cn.DiaChi) AS DiaChi
            FROM dbo.DonThue o
            LEFT JOIN dbo.ChiNhanh cn ON cn.MaChiNhanh = o.MaChiNhanhNhan
            WHERE o.MaDonThue = @id
            """, ("@id", maDonThue));
        if (rows.Count != 1) throw new InvalidOperationException("Không tìm thấy đơn thuê.");

        var don = rows[0];
        if (!string.Equals(Convert.ToString(don["HinhThucNhan"]), "GIAOHANG", StringComparison.Ordinal))
            throw new InvalidOperationException("Đơn nhận tại cửa hàng xử lý đổi trực tiếp tại quầy, không tạo phiếu vận chuyển.");
        if (!string.Equals(Convert.ToString(don["TrangThai"]), "DANG_THUE", StringComparison.Ordinal))
            throw new InvalidOperationException("Chỉ tạo phiếu đổi hàng cho đơn đang ở trạng thái Đang thuê.");

        var idObj = await NhanVienDb.Rows(c, null, """
            INSERT dbo.VanChuyenDon(MaDonThue, MaTaiKhoanVanChuyen, LoaiNhiemVu, TrangThai, DiaChi, TenNguoiLienHe, SoDienThoaiLienHe, GhiChu)
            OUTPUT INSERTED.MaVanChuyen
            VALUES (@don, @shipper, 'DOI_HANG', 'CHO_XU_LY', @dc, @ten, @sdt, @gc)
            """,
            ("@don", maDonThue),
            ("@shipper", maShipper),
            ("@dc", ChuanHoa(diaChi, 500) ?? don["DiaChi"]),
            ("@ten", don["TenNguoiNhan"]),
            ("@sdt", don["SoDienThoaiNhan"]),
            ("@gc", noiDung));
        var maVc = Convert.ToInt32(idObj[0]["MaVanChuyen"]);
        await ThemLoTrinhInternalAsync(c, maVc, "Tạo phiếu đổi hàng", Convert.ToString(don["DiaChi"]) ?? "—", noiDung);
        return maVc;
    }

    public async Task CapNhatDoiHangAsync(int maVanChuyen, int maShipper, string thaoTac, string? tinhTrangHang = null, string? ghiChu = null)
    {
        await using var c = db.OpenConnection();
        await c.OpenAsync();

        var rows = await NhanVienDb.Rows(c, null,
            "SELECT MaDonThue, TrangThai, DiaChi FROM dbo.VanChuyenDon WHERE MaVanChuyen = @id AND LoaiNhiemVu = 'DOI_HANG'",
            ("@id", maVanChuyen));
        if (rows.Count != 1) throw new InvalidOperationException("Không tìm thấy phiếu đổi hàng.");
        var maDon = Convert.ToInt32(rows[0]["MaDonThue"]);
        var tt = Convert.ToString(rows[0]["TrangThai"]);
        var dc = Convert.ToString(rows[0]["DiaChi"]) ?? "Địa chỉ khách hàng";

        if (thaoTac == "batdau" && tt == "CHO_XU_LY")
        {
            await NhanVienDb.Execute(c, null, """
                UPDATE dbo.VanChuyenDon
                SET TrangThai = 'DANG_THUC_HIEN',
                    MaTaiKhoanVanChuyen = @shipper,
                    ThoiDiemBatDau = SYSUTCDATETIME()
                WHERE MaVanChuyen = @id
                """, ("@id", maVanChuyen), ("@shipper", maShipper));
            await ThemLoTrinhInternalAsync(c, maVanChuyen, "Đang đến lấy hàng đổi", dc, "Vận chuyển đang trên đường tới lấy hàng cũ từ khách");
            var donRows = await NhanVienDb.Rows(c, null, "SELECT MaTaiKhoan, TenNguoiNhan FROM dbo.DonThue WHERE MaDonThue = @id", ("@id", maDon));
            if (donRows.Count == 1)
            {
                await emailService.GuiChoTaiKhoanAsync(
                    Convert.ToInt32(donRows[0]["MaTaiKhoan"]),
                    "DANG_LAY_DOI_HANG",
                    $"[Dragneel] Vận chuyển đang đến lấy hàng đổi đơn #{maDon}",
                    $"Xin chào {donRows[0]["TenNguoiNhan"]},\nNhân viên vận chuyển Dragneel đang trên đường đến địa chỉ {dc} để nhận lại trang phục cần đổi của đơn #{maDon}.",
                    maDonThue: maDon);
            }
        }
        else if (thaoTac == "ve_shop" && tt == "DANG_THUC_HIEN")
        {
            await NhanVienDb.Execute(c, null, """
                UPDATE dbo.VanChuyenDon
                SET TrangThai = 'DA_LAY_VE_SHOP',
                    MaTaiKhoanVanChuyen = COALESCE(MaTaiKhoanVanChuyen, @shipper),
                    TinhTrangHang = COALESCE(@tt, TinhTrangHang)
                WHERE MaVanChuyen = @id
                """, ("@id", maVanChuyen), ("@shipper", maShipper), ("@tt", ChuanHoa(tinhTrangHang, 500) ?? "Đã thu hàng cũ về shop"));
            await ThemLoTrinhInternalAsync(c, maVanChuyen, "Đã mang hàng về shop", "Cửa hàng Dragneel", ChuanHoa(ghiChu, 500) ?? "Chờ nhân viên shop kiểm tra và giao đồ đổi mới");
            var donRows = await NhanVienDb.Rows(c, null, "SELECT MaTaiKhoan, TenNguoiNhan FROM dbo.DonThue WHERE MaDonThue = @id", ("@id", maDon));
            if (donRows.Count == 1)
            {
                await emailService.GuiChoTaiKhoanAsync(
                    Convert.ToInt32(donRows[0]["MaTaiKhoan"]),
                    "DA_VE_SHOP_DOI_HANG",
                    $"[Dragneel] Hàng đổi đơn #{maDon} đã về tới cửa hàng",
                    $"Xin chào {donRows[0]["TenNguoiNhan"]},\nTrang phục đổi của đơn #{maDon} đã được mang về cửa hàng Dragneel để nhân viên kiểm tra và chuẩn bị đồ mới giao lại cho bạn.",
                    maDonThue: maDon);
            }
        }
        else if (thaoTac == "hoanthanh" && (tt == "DA_GIAO_LAI" || tt == "DANG_THUC_HIEN"))
        {
            await NhanVienDb.Execute(c, null, """
                UPDATE dbo.VanChuyenDon
                SET TrangThai = 'HOAN_THANH',
                    MaTaiKhoanVanChuyen = COALESCE(MaTaiKhoanVanChuyen, @shipper),
                    ThoiDiemHoanThanh = SYSUTCDATETIME(),
                    TinhTrangHang = COALESCE(@tt, TinhTrangHang),
                    GhiChu = COALESCE(@gc, GhiChu)
                WHERE MaVanChuyen = @id
                """,
                ("@id", maVanChuyen),
                ("@shipper", maShipper),
                ("@tt", ChuanHoa(tinhTrangHang, 500) ?? "Đã giao hàng đổi mới cho khách"),
                ("@gc", ChuanHoa(ghiChu, 1000)));
            await ThemLoTrinhInternalAsync(c, maVanChuyen, "Đã giao hàng đổi thành công", dc, ChuanHoa(tinhTrangHang, 500));

            var donRows = await NhanVienDb.Rows(c, null, "SELECT MaTaiKhoan, TenNguoiNhan FROM dbo.DonThue WHERE MaDonThue = @id", ("@id", maDon));
            if (donRows.Count == 1)
            {
                await emailService.GuiChoTaiKhoanAsync(
                    Convert.ToInt32(donRows[0]["MaTaiKhoan"]),
                    "DA_DOI_HANG",
                    $"[Dragneel] Đã giao hàng đổi thành công cho đơn #{maDon}",
                    $"Xin chào {donRows[0]["TenNguoiNhan"]},\nĐơn hàng đổi cho đơn #{maDon} đã được vận chuyển Dragneel giao tận tay bạn thành công.",
                    maDonThue: maDon);
            }
        }
        else if (thaoTac == "thatbai" && (tt == "DANG_THUC_HIEN" || tt == "DA_GIAO_LAI"))
        {
            var lyDo = ChuanHoa(ghiChu, 500) ?? throw new InvalidOperationException("Vui lòng nhập lý do đổi hàng thất bại.");
            await NhanVienDb.Execute(c, null, """
                UPDATE dbo.VanChuyenDon
                SET TrangThai = 'THAT_BAI',
                    MaTaiKhoanVanChuyen = COALESCE(MaTaiKhoanVanChuyen, @shipper),
                    ThoiDiemHoanThanh = SYSUTCDATETIME(),
                    LyDoThatBai = @lyDo
                WHERE MaVanChuyen = @id
                """, ("@id", maVanChuyen), ("@shipper", maShipper), ("@lyDo", lyDo));
            await ThemLoTrinhInternalAsync(c, maVanChuyen, "Đổi hàng thất bại", dc, lyDo);
        }
        else
        {
            throw new InvalidOperationException("Không thể thực hiện thao tác này với trạng thái hiện tại.");
        }
    }

    static Task ThemLoTrinhInternalAsync(System.Data.Common.DbConnection c, int maVanChuyen, string cotMoc, string viTri, string? ghiChu) =>
        NhanVienDb.Execute(c, null, """
            INSERT dbo.LoTrinhVanChuyen(MaVanChuyen, CotMoc, ViTri, GhiChu)
            VALUES (@vc, @moc, @vt, @gc)
            """, ("@vc", maVanChuyen), ("@moc", cotMoc), ("@vt", viTri), ("@gc", ghiChu));

    async Task<Dictionary<string, object?>> LayNhiemVuAsync(int maVanChuyen, string loaiMongDoi, string trangThaiMongDoi)
    {
        await using var c = db.OpenConnection();
        await c.OpenAsync();
        var rows = await NhanVienDb.Rows(c, null,
            "SELECT * FROM dbo.VanChuyenDon WHERE MaVanChuyen = @id", ("@id", maVanChuyen));
        if (rows.Count != 1) throw new InvalidOperationException("Không tìm thấy phiếu vận chuyển.");

        var r = rows[0];
        if (!string.Equals(Convert.ToString(r["LoaiNhiemVu"]), loaiMongDoi, StringComparison.Ordinal))
            throw new InvalidOperationException("Loại nhiệm vụ vận chuyển không khớp.");
        if (!string.Equals(Convert.ToString(r["TrangThai"]), trangThaiMongDoi, StringComparison.Ordinal))
            throw new InvalidOperationException("Trạng thái phiếu vận chuyển đã thay đổi, vui lòng tải lại trang.");
        return r;
    }

    static string? ChuanHoa(string? s, int max)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var t = s.Trim();
        return t.Length > max ? t[..max] : t;
    }
}
