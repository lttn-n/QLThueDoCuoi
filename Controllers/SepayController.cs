using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.Services;

namespace QLThueDoCuoi.Controllers;

public record SepayEvent(long Id, string? AccountNumber, string? TransferType,
    decimal TransferAmount, string? Content);

[ApiController]
public class SepayController(IConfiguration config, KhoTrangPhucService kho, ILogger<SepayController> log, EmailThongBaoService emailSvc, NhanVienDb db) : ControllerBase
{
    [AllowAnonymous, IgnoreAntiforgeryToken, HttpPost("/payment/sepay/webhook")]
    public async Task<IActionResult> Receive([FromBody] SepayEvent payment)
    {
        var key = config["Sepay:WebhookKey"];
        var account = config["Sepay:AccountNumber"];
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(account))
        {
            log.LogWarning("SePay webhook: thiếu Sepay:WebhookKey hoặc Sepay:AccountNumber trong cấu hình.");
            return StatusCode(503);
        }
        var expected = Encoding.UTF8.GetBytes("Apikey " + key);
        var supplied = Encoding.UTF8.GetBytes(Request.Headers.Authorization.ToString());
        if (!CryptographicOperations.FixedTimeEquals(expected,supplied))
        {
            log.LogWarning("SePay webhook: header Authorization không khớp 'Apikey <WebhookKey>'.");
            return Unauthorized();
        }
        if (payment.Id <= 0) return BadRequest();
        if (payment.TransferType != "in" || payment.AccountNumber != account || payment.TransferAmount <= 0)
        {
            log.LogWarning("SePay webhook #{Id} bị bỏ qua: type={Type}, tài khoản nhận={Acc} (cấu hình={Cfg}), số tiền={Amt}.",
                payment.Id, payment.TransferType, payment.AccountNumber, account, payment.TransferAmount);
            return Ok(new { success=true });
        }

        // Ngân hàng hay dán thêm mã giao dịch ngay sau nội dung (vd. "DSCOC8FT26..."), nên chỉ cần số đơn không dính thêm chữ số.
        var ids = Regex.Matches(payment.Content ?? "", @"DSCOC([1-9][0-9]{0,9})(?![0-9])",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            .Select(m => m.Groups[1].Value).Distinct().ToList();
        if (ids.Count != 1 || !int.TryParse(ids[0],out var id))
        {
            log.LogWarning("SePay webhook #{Id} bị bỏ qua: nội dung '{Content}' không có đúng một mã DSCOC<số đơn>.", payment.Id, payment.Content);
            return Ok(new { success=true });
        }

        var inserted = await kho.ThucHienTrongKhoaKhoAsync<int>(async (c,t,ct) => {
            var seen = await NhanVienDb.Rows(c,t,
                "SELECT TransactionId FROM dbo.SepayReceipt WHERE TransactionId=@txn",("@txn",payment.Id));
            if (seen.Count > 0) return 0;

            var orders = await NhanVienDb.Rows(c,t,"""
                SELECT d.TrangThai, SUM(i.TienCoc) AS Deposit,
                    (SELECT COALESCE(SUM(p.SoTien),0) FROM dbo.ThanhToan p
                     WHERE p.MaDonThue=d.MaDonThue AND p.LoaiGiaoDich='THU_COC'
                       AND p.TrangThai='THANH_CONG') AS Paid
                FROM dbo.DonThue d JOIN dbo.ChiTietDonThue i ON d.MaDonThue=i.MaDonThue
                WHERE d.MaDonThue=@id AND d.KenhThanhToan='SEPAY' AND d.PhuongThucThanhToan='CHUYENKHOAN'
                GROUP BY d.MaDonThue,d.TrangThai
                """,("@id",id));
            var order = orders.SingleOrDefault();
            var matched = order != null && order["TrangThai"] is ("CHO_XAC_NHAN" or "DA_XAC_NHAN" or "DANG_THUE")
                && Convert.ToDecimal(order["Deposit"]) - Convert.ToDecimal(order["Paid"]) == payment.TransferAmount;
            await NhanVienDb.Execute(c,t,"""
                INSERT dbo.SepayReceipt(TransactionId,OrderNumber,Amount,Matched)
                VALUES(@txn,@id,@amount,@matched)
                """,("@txn",payment.Id),("@id",id),("@amount",payment.TransferAmount),("@matched",matched));
            if (!matched)
                log.LogWarning("SePay webhook #{Txn} cho đơn {Order} không khớp: đơn={Found}, trạng thái={St}, cọc={Dep}, đã trả={Paid}, số tiền chuyển={Amt}.",
                    payment.Id, id, order != null, order?["TrangThai"], order?["Deposit"], order?["Paid"], payment.TransferAmount);
            else log.LogInformation("SePay webhook #{Txn}: đã ghi nhận tiền cọc {Amt} cho đơn {Order}.", payment.Id, payment.TransferAmount, id);
            if (!matched) return 0;
            return await NhanVienDb.Execute(c,t,"""
                INSERT dbo.ThanhToan(MaDonThue,LoaiGiaoDich,SoTien,PhuongThuc,TrangThai,MaThamChieu,ThoiDiemHoanTat,GhiChu)
                VALUES(@id,'THU_COC',@amount,'CHUYENKHOAN','THANH_CONG',@ref,SYSUTCDATETIME(),'SePay MB')
                """,("@id",id),("@amount",payment.TransferAmount),("@ref","SEPAY:"+payment.Id.ToString(CultureInfo.InvariantCulture)));
        });
        if (inserted > 0)
        {
            var donRows = await db.Query("SELECT MaTaiKhoan, TenNguoiNhan FROM dbo.DonThue WHERE MaDonThue = @id", ("@id", id));
            if (donRows.Count == 1)
            {
                await emailSvc.GuiChoTaiKhoanAsync(
                    Convert.ToInt32(donRows[0]["MaTaiKhoan"]),
                    "THANH_TOAN_COC",
                    $"[Dragneel] Thanh toán cọc đơn #{id} thành công",
                    $"Xin chào {donRows[0]["TenNguoiNhan"]},\nDragneel đã nhận được khoản thanh toán cọc {payment.TransferAmount:N0} đ cho đơn thuê #{id} (Mã giao dịch: SEPAY:{payment.Id}).\nCảm ơn bạn đã đặt cọc giữ đơn!",
                    maDonThue: id);
            }
        }
        return Ok(new { success=true });
    }
}
