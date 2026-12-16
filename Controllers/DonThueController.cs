using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLThueDoCuoi.Services;
using System.Security.Claims;
using QLThueDoCuoi.ViewModels;
namespace QLThueDoCuoi.Controllers;
[Authorize(Roles="KHACHHANG")]
public sealed class DonThueController(DonThueKhachHangService svc, ThanhToanKhachHangService thanhToan, DatDonService datDon, QLThueDoCuoi.Repositories.ChiNhanhRepository chiNhanh, QLThueDoCuoi.Repositories.VanChuyenRepository vanChuyen):Controller
{
 private int Tk()=>int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
 public async Task<IActionResult> Index(){
    var ds=await svc.DanhSach(Tk());
    ViewBag.SanPham=await svc.SanPhamTheoDon(Tk());
    ViewBag.ChiNhanh=await chiNhanh.DanhSach();
    return View(ds);
 }
 public async Task<IActionResult> Details(int id){
    var (don,chiTiet)=await svc.ChiTiet(Tk(),id);
    if(don is null)return NotFound();
    var ps=await thanhToan.LichSu(Tk(),id);
    ViewBag.Payments=ps;
    ViewBag.Items=chiTiet;
    var daCoc=ps.Where(p=>Equals(p["LoaiGiaoDich"],"THU_COC")&&Equals(p["TrangThai"],"THANH_CONG")).Sum(p=>Convert.ToDecimal(p["SoTien"]));
    ViewBag.DonView=new DonView(don,chiTiet,daCoc);
    ViewBag.ChiNhanh=await chiNhanh.DanhSach();
    ViewBag.LoTrinhVanChuyen=await vanChuyen.LoTrinhTheoDonAsync(id);
    ViewBag.ThongBaoEmail=await vanChuyen.EmailTheoDonAsync(id,Tk());
    return View(don);
 }

 [HttpGet]
 public async Task<IActionResult> ChiTietModal(int id){
    var (don,chiTiet)=await svc.ChiTiet(Tk(),id);
    if(don is null)return NotFound();
    var ps=await thanhToan.LichSu(Tk(),id);
    var daCoc=ps.Where(p=>Equals(p["LoaiGiaoDich"],"THU_COC")&&Equals(p["TrangThai"],"THANH_CONG")).Sum(p=>Convert.ToDecimal(p["SoTien"]));
    ViewBag.DonView=new DonView(don,chiTiet,daCoc);
    ViewBag.ChiNhanh=await chiNhanh.DanhSach();
    ViewBag.LoTrinhVanChuyen=await vanChuyen.LoTrinhTheoDonAsync(id);
    ViewBag.ThongBaoEmail=await vanChuyen.EmailTheoDonAsync(id,Tk());
    Response.Headers.CacheControl="no-store";
    return PartialView("_ChiTietModal",don);
 }

 // Khách hủy đơn từ cửa sổ "Hủy đơn hàng": chọn lý do (hoặc nhập lý do khác) rồi quay về danh sách đơn.
 [HttpPost,ValidateAntiForgeryToken]
 public async Task<IActionResult> Huy(int id,string? lyDo,string? lyDoKhac,[FromServices] EmailThongBaoService emailSvc){
    var ly=lyDo=="__khac"?lyDoKhac:lyDo;
    try{
        await datDon.HuyDonAsync(Tk(),id,ly);
        await emailSvc.GuiChoTaiKhoanAsync(Tk(),"HUY_DON",$"[Dragneel] Đã hủy đơn thuê #{id}",$"Đơn thuê #{id} của bạn đã được hủy thành công.",maDonThue:id);
        TempData["ThongBao"]=$"Đã hủy đơn #{id}.";
    }
    catch(InvalidOperationException ex){TempData["ThongBaoLoi"]=ex.Message;}
    return RedirectToAction(nameof(Index));
 }

 [HttpPost,ValidateAntiForgeryToken]
 public async Task<IActionResult> YeuCauDoiHang(int id,string lyDoDoi,[FromServices] VanChuyenService vcService,[FromServices] EmailThongBaoService emailSvc){
    try{
        await vcService.KhachYeuCauDoiHangAsync(id,Tk(),lyDoDoi);
        await emailSvc.GuiChoTaiKhoanAsync(Tk(),"YEU_CAU_DOI_HANG",$"[Dragneel] Đã tiếp nhận yêu cầu đổi hàng đơn #{id}",$"Yêu cầu đổi hàng cho đơn #{id} (Lý do: {lyDoDoi}) đã được gửi tới nhân viên Dragneel.",maDonThue:id);
        TempData["ThongBao"]=$"Đã gửi yêu cầu đổi hàng cho đơn #{id}. Nhân viên sẽ duyệt và điều phối vận chuyển.";
    }catch(InvalidOperationException ex){TempData["ThongBaoLoi"]=ex.Message;}
    return RedirectToAction(nameof(Details),new{id});
 }

 [HttpPost,ValidateAntiForgeryToken]
 public async Task<IActionResult> DoiNoiNhan(int id,string? diaChi,int? maChiNhanh){
    try{await datDon.DoiNoiNhanAsync(Tk(),id,diaChi,maChiNhanh);TempData["ThongBao"]=$"Đã cập nhật nơi nhận cho đơn #{id}.";}
    catch(InvalidOperationException ex){TempData["ThongBaoLoi"]=ex.Message;}
    return RedirectToAction(nameof(Index));
 }

 // Trang thanh toán dạng cửa sổ giữa màn hình (sau khi đặt đơn chuyển khoản). Hết hạn/không áp dụng thì về chi tiết đơn.
 public async Task<IActionResult> ThanhToan(int id){
    var (don,chiTiet)=await svc.ChiTiet(Tk(),id);
    if(don is null)return NotFound();
    var kenh=Convert.ToString(don.GetValueOrDefault("KenhThanhToan"));
    var trangThai=Convert.ToString(don["TrangThai"]);
    var sepay=kenh=="SEPAY"; // MB qua SePay: cửa sổ chỉ có mã QR đặt cọc, không giới hạn thời gian, tự đóng khi ngân hàng báo tiền vào
    var conHan=sepay||DateTime.UtcNow<DateTime.SpecifyKind(Convert.ToDateTime(don["NgayDat"]),DateTimeKind.Utc).AddSeconds(1000);
    if(!Equals(don["PhuongThucThanhToan"],"CHUYENKHOAN")||kenh is not ("MOMO" or "MB" or "SEPAY")||!conHan||trangThai=="DA_HUY")
        return RedirectToAction(nameof(Details),new{id});
    var payments=await thanhToan.LichSu(Tk(),id);
    if(sepay){
        // Luôn mở biên lai: nếu cọc đã vào thì hiện trạng thái thành công, không đẩy khách đi chỗ khác.
        if(!DaDatCoc(chiTiet,payments)&&trangThai is not ("CHO_XAC_NHAN" or "DA_XAC_NHAN" or "DANG_THUE"))
            return RedirectToAction(nameof(Details),"DonThue",new{id},"thanh-toan");
    }
    ViewBag.Payments=payments;
    ViewBag.Items=chiTiet;return View(don);
 }

 static bool DaDatCoc(List<Dictionary<string,object?>> chiTiet,List<Dictionary<string,object?>> payments){
    var coc=chiTiet.Sum(d=>Convert.ToDecimal(d["TienCoc"]));
    var da=payments.Where(p=>Equals(p["LoaiGiaoDich"],"THU_COC")&&Equals(p["TrangThai"],"THANH_CONG")).Sum(p=>Convert.ToDecimal(p["SoTien"]));
    return coc>0&&da>=coc;
 }

 // Từ biên lai MB: huỷ đơn chưa trả tiền, đưa món về giỏ và mở lại form xác nhận đơn để đặt lại.
 [HttpPost,ValidateAntiForgeryToken]
 public async Task<IActionResult> DatLai(int id){
    try{
        var ids=await datDon.HuyDeDatLaiAsync(Tk(),id);
        if(ids.Count==0){TempData["ThongBaoLoi"]="Các sản phẩm của đơn không còn cho thuê. Hãy chọn lại sản phẩm khác.";return RedirectToAction("Index","GioThue");}
        return Redirect(Url.Action("Checkout","GioThue")+"?"+string.Join("&",ids.Select(x=>"chon="+x)));
    }catch(InvalidOperationException ex){
        TempData["ThongBaoLoi"]=ex.Message;
        return RedirectToAction(nameof(Details),new{id});
    }
 }

 // Biên lai MB/SePay gọi định kỳ để biết ngân hàng đã báo tiền cọc vào chưa.
 [HttpGet]
 public async Task<IActionResult> TrangThaiCoc(int id){
    var (don,chiTiet)=await svc.ChiTiet(Tk(),id);
    if(don is null)return NotFound();
    var ps=await thanhToan.LichSu(Tk(),id);
    var ok=DaDatCoc(chiTiet,ps);
    var moi=ps.FirstOrDefault(p=>Equals(p["LoaiGiaoDich"],"THU_COC")&&Equals(p["TrangThai"],"THANH_CONG"));
    string ngay="";
    if(ok&&moi is not null){
        var at=moi.GetValueOrDefault("ThoiDiemHoanTat") is DateTime h?h:moi["NgayTao"];
        if(at is DateTime d)ngay=d.AddHours(7).ToString("dd/MM/yyyy HH:mm:ss");
    }
    Response.Headers.CacheControl="no-store";
    return Json(new{daCoc=ok,ma=ok?Convert.ToString(moi?["MaThamChieu"]):"",ngay});
 }

 [HttpPost]
 public async Task<IActionResult> BaoChuyenKhoan(int id,string loai,string? ma)
 {
    try
    {
        await thanhToan.BaoChuyenKhoan(Tk(),id,loai,ma);
        TempData["ThongBao"]="Đã gửi mã giao dịch. Cửa hàng sẽ đối soát khoản chuyển.";
    }
    catch (InvalidOperationException ex) { TempData["ThongBaoLoi"]=ex.Message; }
    catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 2601 or 2627)
    { TempData["ThongBaoLoi"]="Mã giao dịch này đã được ghi nhận."; }
    return RedirectToAction(nameof(Details),new {id});
 }
}
