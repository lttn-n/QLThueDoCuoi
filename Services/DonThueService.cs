using QLThueDoCuoi.Repositories;
namespace QLThueDoCuoi.Services;
public sealed class DonThueService(KhoTrangPhucService kho)
{
    public Task<int> Change(int id, string action, decimal phiHuHong = 0, string? ghiChu = null)
    {
        if (phiHuHong < 0 || phiHuHong > 9999999999999999m || (ghiChu?.Length ?? 0) > 1000)
            throw new InvalidOperationException("Phí hoặc ghi chú không hợp lệ.");

        return kho.ThucHienTrongKhoaKhoAsync<int>(async (c, t, ct) =>
        {
            var rows = await NhanVienDb.Rows(c, t,
                "SELECT TrangThai, HinhThucNhan, DiaChiNhan, TenNguoiNhan, SoDienThoaiNhan FROM dbo.DonThue WITH(UPDLOCK,HOLDLOCK) WHERE MaDonThue=@id",
                ("@id", id));
            if (rows.Count != 1) throw new InvalidOperationException("Không tìm thấy đơn.");
            var don = rows[0];
            var old = Convert.ToString(don["TrangThai"]);
            string next;

            var details = await NhanVienDb.Rows(c, t,
                "SELECT MaChiTietDonThue,TrangThai,SoLuong,(SELECT COUNT(*) FROM dbo.BoTrangPhucTrongDon a WHERE a.MaChiTietDonThue=d.MaChiTietDonThue) AS SoBo FROM dbo.ChiTietDonThue d WHERE MaDonThue=@id",
                ("@id", id));
            if (details.Count == 0) throw new InvalidOperationException("Đơn chưa có chi tiết.");

            if (action == "duyet" && old == "CHO_XAC_NHAN")
            {
                foreach (var d in details)
                {
                    if (Convert.ToString(d["TrangThai"]) != "GIU_CHO")
                        throw new InvalidOperationException("Chi tiết không hợp lệ.");
                    if (Convert.ToInt32(d["SoBo"]) != Convert.ToInt32(d["SoLuong"]))
                        await kho.PhanBoDongAsync(c, t, Convert.ToInt32(d["MaChiTietDonThue"]), ct);
                }
                next = "DA_XAC_NHAN";

                // Tự động đẩy sang bộ phận Vận chuyển nếu khách chọn Giao tận nơi
                if (string.Equals(Convert.ToString(don["HinhThucNhan"]), "GIAOHANG", StringComparison.Ordinal))
                {
                    var coVc = await NhanVienDb.Rows(c, t,
                        "SELECT TOP 1 MaVanChuyen FROM dbo.VanChuyenDon WHERE MaDonThue=@id AND LoaiNhiemVu='GIAO_HANG' AND TrangThai IN ('CHO_XU_LY','DANG_THUC_HIEN')",
                        ("@id", id));
                    if (coVc.Count == 0)
                    {
                        var vcIdRows = await NhanVienDb.Rows(c, t, """
                            INSERT dbo.VanChuyenDon(MaDonThue, LoaiNhiemVu, TrangThai, DiaChi, TenNguoiLienHe, SoDienThoaiLienHe, GhiChu)
                            OUTPUT INSERTED.MaVanChuyen
                            VALUES (@don, 'GIAO_HANG', 'CHO_XU_LY', @dc, @ten, @sdt, N'Nhân viên đã duyệt đơn, chờ vận chuyển tiếp nhận')
                            """,
                            ("@don", id),
                            ("@dc", don["DiaChiNhan"]),
                            ("@ten", don["TenNguoiNhan"]),
                            ("@sdt", don["SoDienThoaiNhan"]));

                        if (vcIdRows.Count > 0)
                        {
                            var maVc = Convert.ToInt32(vcIdRows[0]["MaVanChuyen"]);
                            await NhanVienDb.Execute(c, t, """
                                INSERT dbo.LoTrinhVanChuyen(MaVanChuyen, CotMoc, ViTri, GhiChu)
                                VALUES (@vc, N'Đã tiếp nhận đơn', N'Cửa hàng Dragneel', N'Nhân viên bán hàng đã duyệt đơn, chuyển sang bộ phận vận chuyển')
                                """, ("@vc", maVc));
                        }
                    }
                }
            }
            else if (action == "giao" && old == "DA_XAC_NHAN")
            {
                if (details.Any(d => Convert.ToString(d["TrangThai"]) != "GIU_CHO" || Convert.ToInt32(d["SoBo"]) != Convert.ToInt32(d["SoLuong"])))
                    throw new InvalidOperationException("Đơn chưa phân đủ bộ.");
                var badStock = await NhanVienDb.Rows(c, t, @"SELECT TOP 1 b.MaQuanLy, b.TinhTrang FROM dbo.BoTrangPhuc b JOIN dbo.BoTrangPhucTrongDon a ON a.MaBoTrangPhuc=b.MaBoTrangPhuc JOIN dbo.ChiTietDonThue d ON d.MaChiTietDonThue=a.MaChiTietDonThue WHERE d.MaDonThue=@id AND b.TinhTrang<>'SAN_SANG'", ("@id", id));
                if (badStock.Count > 0)
                    throw new InvalidOperationException($"Bộ trang phục {badStock[0]["MaQuanLy"]} chưa ở trạng thái Sẵn sàng ({badStock[0]["TinhTrang"]}).");
                var badDate = await NhanVienDb.Rows(c, t, @"SELECT TOP 1 d.NgayNhan FROM dbo.ChiTietDonThue d WHERE d.MaDonThue=@id AND d.NgayNhan>CONVERT(date,DATEADD(hour,7,SYSUTCDATETIME())) ORDER BY d.NgayNhan", ("@id", id));
                if (badDate.Count > 0)
                {
                    var ngayNhan = Convert.ToDateTime(badDate[0]["NgayNhan"]).ToString("dd/MM/yyyy");
                    throw new InvalidOperationException($"Chưa tới ngày giao hàng theo lịch của đơn (ngày nhận: {ngayNhan}).");
                }
                await NhanVienDb.Execute(c, t, @"UPDATE b SET TinhTrang='DANG_THUE' FROM dbo.BoTrangPhuc b JOIN dbo.BoTrangPhucTrongDon a ON a.MaBoTrangPhuc=b.MaBoTrangPhuc JOIN dbo.ChiTietDonThue d ON d.MaChiTietDonThue=a.MaChiTietDonThue WHERE d.MaDonThue=@id; UPDATE dbo.ChiTietDonThue SET TrangThai='DA_GIAO',ThoiDiemGiao=SYSUTCDATETIME() WHERE MaDonThue=@id;", ("@id", id));
                next = "DANG_THUE";
            }
            else if (action == "tra" && old == "DANG_THUE")
            {
                if (details.Any(d => Convert.ToString(d["TrangThai"]) != "DA_GIAO"))
                    throw new InvalidOperationException("Chi tiết chưa giao đầy đủ.");
                await NhanVienDb.Execute(c, t, @"UPDATE b SET TinhTrang='DANG_GIAT' FROM dbo.BoTrangPhuc b JOIN dbo.BoTrangPhucTrongDon a ON a.MaBoTrangPhuc=b.MaBoTrangPhuc JOIN dbo.ChiTietDonThue d ON d.MaChiTietDonThue=a.MaChiTietDonThue WHERE d.MaDonThue=@id; UPDATE dbo.ChiTietDonThue SET TrangThai='DA_TRA',ThoiDiemTra=SYSUTCDATETIME(),TinhTrangKhiTra=@gc,PhiTraTre=CASE WHEN DATEDIFF(day,NgayTraDuKien,CONVERT(date,DATEADD(hour,7,SYSUTCDATETIME())))>0 THEN DATEDIFF(day,NgayTraDuKien,CONVERT(date,DATEADD(hour,7,SYSUTCDATETIME())))*GiaNgayThemKhiThue*SoLuong ELSE 0 END,PhiHuHong=CASE WHEN MaChiTietDonThue=(SELECT MIN(MaChiTietDonThue) FROM dbo.ChiTietDonThue WHERE MaDonThue=@id) THEN @phi ELSE 0 END WHERE MaDonThue=@id;", ("@id", id), ("@gc", ghiChu), ("@phi", phiHuHong));
                next = "HOAN_TAT";
            }
            else if (action == "huy" && (old == "CHO_XAC_NHAN" || old == "DA_XAC_NHAN"))
            {
                if (details.Any(d => Convert.ToString(d["TrangThai"]) != "GIU_CHO"))
                    throw new InvalidOperationException("Không thể hủy đơn đã giao.");
                await NhanVienDb.Execute(c, t, "UPDATE dbo.ChiTietDonThue SET TrangThai='DA_HUY' WHERE MaDonThue=@id", ("@id", id));
                await NhanVienDb.Execute(c, t, "UPDATE dbo.VanChuyenDon SET TrangThai='DA_HUY' WHERE MaDonThue=@id AND TrangThai IN ('CHO_XU_LY','DANG_THUC_HIEN')", ("@id", id));
                next = "DA_HUY";
            }
            else throw new InvalidOperationException("Không thể chuyển trạng thái này.");

            return await NhanVienDb.Execute(c, t, "UPDATE dbo.DonThue SET TrangThai=@tt WHERE MaDonThue=@id", ("@tt", next), ("@id", id));
        });
    }
}
