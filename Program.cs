using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Data;
using QLThueDoCuoi.Models;
using QLThueDoCuoi.Repositories;
using QLThueDoCuoi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<QLThueDoCuoi.Repositories.DiemDb>();
builder.Services.AddScoped<QLThueDoCuoi.Repositories.BoSuuTapRepository>();
builder.Services.AddScoped<QLThueDoCuoi.Repositories.KhuyenMaiRepository>();
builder.Services.AddScoped<QLThueDoCuoi.Services.LichHenService>();
builder.Services.AddScoped<QLThueDoCuoi.Services.DonThueKhachHangService>();
builder.Services.AddScoped<QLThueDoCuoi.Repositories.LichHenRepository>();
builder.Services.AddScoped<QLThueDoCuoi.Repositories.ChiNhanhRepository>();
builder.Services.AddScoped<QLThueDoCuoi.Services.ChiNhanhQuanTriService>();
builder.Services.AddScoped<QLThueDoCuoi.Services.KhuyenMaiQuanTriService>();
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "DragneelWedding.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

        options.LoginPath = "/TaiKhoan/Login";
        options.AccessDeniedPath = "/TaiKhoan/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<KetNoiDatabase>();
builder.Services.AddScoped<LoaiSanPhamRepository>();
builder.Services.AddScoped<SanPhamRepository>();
builder.Services.AddScoped<GioThueRepository>();
builder.Services.AddScoped<KhuyenMaiService>();
builder.Services.AddScoped<DatDonService>();
builder.Services.AddScoped<ThanhToanKhachHangService>();
builder.Services.AddScoped<TaiKhoanRepository>();
builder.Services.AddSingleton<IPasswordHasher<TaiKhoan>, PasswordHasher<TaiKhoan>>();
builder.Services.AddScoped<ITaiKhoanService, TaiKhoanService>();
builder.Services.AddScoped<IGioThueService, GioThueService>();
builder.Services.AddScoped<ITrangChuService, TrangChuService>();
builder.Services.AddScoped<NhanVienDb>();
builder.Services.AddScoped<DonThueRepository>();
builder.Services.AddScoped<NhanVienRepository>();
builder.Services.AddScoped<ThanhToanRepository>();

builder.Services.AddScoped<KhoTrangPhucService>(sp =>
    new KhoTrangPhucService(() =>
        sp.GetRequiredService<KetNoiDatabase>()
        .TaoKetNoi(
            Microsoft.Data.SqlClient.SqlClientFactory.Instance
        )));

builder.Services.AddScoped<DonThueService>();
builder.Services.AddScoped<NhanVienService>();
builder.Services.AddScoped<ThanhToanNhanVienService>();
builder.Services.AddScoped<VanChuyenRepository>();
builder.Services.AddScoped<VanChuyenService>();
builder.Services.AddScoped<EmailThongBaoService>();
builder.Services.AddHostedService<LichHenNhacNhoService>();
var app = builder.Build();
await DamBaoSchemaDatDon.ChayAsync(app.Services);
await DamBaoSchemaVanChuyen.ChayAsync(app.Services);
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public partial class Program { }
