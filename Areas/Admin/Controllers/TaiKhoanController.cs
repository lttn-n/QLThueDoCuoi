using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Models;
using QLThueDoCuoi.Repositories;

namespace QLThueDoCuoi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "ADMIN")]
public class TaiKhoanController(
    NhanVienDb db,
    IPasswordHasher<TaiKhoan> hasher) : Controller
{
    static readonly HashSet<string> ValidRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "ADMIN", "NHANVIEN", "VANCHUYEN", "KHACHHANG"
    };

    [HttpGet]
    public async Task<IActionResult> Index(string? role = null)
    {
        var rows = await db.Query("""
            SELECT MaTaiKhoan, HoTen, Email, SoDienThoai, VaiTro, TrangThai, NgayTao
            FROM dbo.TaiKhoan
            WHERE VaiTro IN ('ADMIN', 'NHANVIEN', 'VANCHUYEN', 'KHACHHANG')
              AND (@role IS NULL OR VaiTro = @role)
            ORDER BY MaTaiKhoan DESC
            """, ("@role", string.IsNullOrWhiteSpace(role) ? DBNull.Value : role.Trim().ToUpperInvariant()));
        ViewBag.RoleFilter = role?.Trim().ToUpperInvariant() ?? "";
        return View(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Create(string hoTen, string? email, string? soDienThoai, string matKhau, string vaiTro)
    {
        var role = (vaiTro ?? "").Trim().ToUpperInvariant();
        if (!ValidRoles.Contains(role))
        {
            TempData["Error"] = "Vai trò chỉ hỗ trợ: ADMIN, NHANVIEN, VANCHUYEN, KHACHHANG.";
            return RedirectToAction(nameof(Index));
        }
        if (string.IsNullOrWhiteSpace(hoTen) || (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(soDienThoai)) || string.IsNullOrWhiteSpace(matKhau) || matKhau.Length < 6)
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ Họ tên, Email hoặc SĐT và Mật khẩu (tối thiểu 6 ký tự).";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var tk = new TaiKhoan { HoTen = hoTen.Trim(), Email = email?.Trim(), SoDienThoai = soDienThoai?.Trim() };
            var hash = hasher.HashPassword(tk, matKhau);
            await db.Execute("""
                INSERT dbo.TaiKhoan(HoTen, Email, SoDienThoai, MatKhauHash, VaiTro, TrangThai)
                VALUES (@ten, @email, @sdt, @hash, @role, 1)
                """,
                ("@ten", tk.HoTen),
                ("@email", string.IsNullOrWhiteSpace(tk.Email) ? DBNull.Value : tk.Email),
                ("@sdt", string.IsNullOrWhiteSpace(tk.SoDienThoai) ? DBNull.Value : tk.SoDienThoai),
                ("@hash", hash),
                ("@role", role));
            TempData["Success"] = $"Đã tạo tài khoản {tk.HoTen} ({role}).";
        }
        catch
        {
            TempData["Error"] = "Không tạo được tài khoản. Email hoặc số điện thoại có thể đã tồn tại.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateRole(int id, string vaiTro, bool trangThai)
    {
        var role = (vaiTro ?? "").Trim().ToUpperInvariant();
        if (!ValidRoles.Contains(role))
        {
            TempData["Error"] = "Vai trò chỉ hỗ trợ: ADMIN, NHANVIEN, VANCHUYEN, KHACHHANG.";
            return RedirectToAction(nameof(Index));
        }

        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentId) && currentId == id && (role != "ADMIN" || !trangThai))
        {
            TempData["Error"] = "Không thể tự hạ quyền hoặc tự khóa tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Index));
        }

        await db.Execute("""
            UPDATE dbo.TaiKhoan
            SET VaiTro = @role, TrangThai = @tt
            WHERE MaTaiKhoan = @id
            """, ("@id", id), ("@role", role), ("@tt", trangThai));
        TempData["Success"] = "Đã cập nhật vai trò & trạng thái tài khoản.";
        return RedirectToAction(nameof(Index));
    }
}
