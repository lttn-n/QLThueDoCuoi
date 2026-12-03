// Trang Đặt đơn thuê: đổi cách nhận/kênh thanh toán, kiểm tra ngày từng sản phẩm, áp mã ưu đãi, cập nhật tổng tiền.
// Chỉ là kiểm tra sơ bộ cho tiện; máy chủ (DatDonService) kiểm tra lại toàn bộ.
(() => {
  const form = document.querySelector('[data-dat-don]');
  if (!form) return;
  const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
  const money = n => Math.round(n).toLocaleString('vi-VN') + '₫';
  const today = form.dataset.today, coc = +form.dataset.coc || 0;
  const rows = $$('[data-rental]');
  let giam = 0, daApDung = '', timer;

  // ---- cách nhận / kênh thanh toán ----
  const doiCach = () => {
    const giao = $('[name=HinhThucNhan]:checked')?.value === 'GIAOHANG';
    for (const [id, bat] of [['pickup', !giao], ['delivery', giao]]) {
      const box = document.getElementById(id); box.hidden = !bat;
      const f = $('input,select', box); f.disabled = !bat; f.required = bat;
    }
    const ck = $('[name=PhuongThucThanhToan]:checked')?.value === 'CHUYENKHOAN', ch = $('#channels');
    ch.hidden = !ck; $$('input', ch).forEach(x => { x.disabled = !ck; x.required = ck; });
    $$('[data-pay-note]').forEach(n => { n.hidden = (n.dataset.payNote === 'CHUYENKHOAN') !== ck; });
    const kenh = ck ? { MOMO: 'MoMo', SEPAY: 'MB Bank' }[$('[name=Kenh]:checked')?.value] : '';
    const nhan = $('#payLabel'); if (nhan) nhan.textContent = ck ? (kenh ? 'QR · ' + kenh : 'Chuyển khoản QR') : 'Tiền mặt';
  };
  $$('[name=HinhThucNhan],[name=PhuongThucThanhToan],[name=Kenh]').forEach(r => r.addEventListener('change', doiCach));
  doiCach();

  // ---- ngày thuê từng sản phẩm + tiền thuê ----
  const addDays = (v, n) => { const d = new Date(v + 'T00:00:00'); d.setDate(d.getDate() + n); return d.toLocaleDateString('sv-SE'); };
  const diff = (a, b) => Math.round((new Date(b + 'T00:00:00') - new Date(a + 'T00:00:00')) / 864e5);
  const tinhDong = row => {
    const [s, e] = $$('input[type=date]', row), err = $('[data-err]', row);
    const goi = +row.dataset.days, max = +row.dataset.max, qty = +row.dataset.qty, gia = +row.dataset.price, them = +row.dataset.extra;
    s.dataset.keepCustom = e.dataset.keepCustom = '1';
    s.min = today; e.min = addDays(s.value && s.value >= today ? s.value : today, 1); e.max = s.value ? addDays(s.value, max) : '';
    let ms = '', me = '';
    if (!s.value) ms = 'Chọn ngày nhận.';
    else if (s.value < today) ms = 'Ngày nhận không được ở quá khứ.';
    if (!e.value) me = 'Chọn ngày trả.';
    else if (s.value && e.value <= s.value) me = 'Ngày trả phải sau ngày nhận.';
    else if (s.value && diff(s.value, e.value) > max) me = `Thuê tối đa ${max} ngày (gói ${goi} ngày + ${max - goi} ngày thêm có phí).`;
    s.setCustomValidity(ms); e.setCustomValidity(me);
    const msg = ms || me; err.hidden = !msg; err.textContent = msg;
    let amount = NaN;
    if (!msg) { const days = diff(s.value, e.value); amount = qty * (gia + Math.max(0, days - goi) * them); }
    $('[data-line-price]', row).textContent = Number.isFinite(amount) ? money(amount) : '—';
    return amount;
  };
  const tinh = () => {
    let thue = 0, hopLe = true;
    rows.forEach(r => { const a = tinhDong(r); if (Number.isFinite(a)) thue += a; else hopLe = false; });
    $('#rent').textContent = hopLe ? money(thue) : '—';
    $('#discount').textContent = giam > 0 ? '-' + money(giam) : '0₫';
    $('#total').textContent = hopLe ? money(Math.max(0, thue - giam) + coc) : '—';
  };

  // ---- mã ưu đãi (tính theo ngày đang chọn) ----
  const code = $('[name=MaUuDai]'), msg = $('[data-voucher-msg]');
  const setMsg = (t, kind) => { msg.hidden = !t; msg.textContent = t || ''; msg.className = 'voucher-msg' + (kind ? ' ' + kind : ''); };
  const apDung = async () => {
    const ma = code.value.trim();
    if (!ma) { giam = 0; daApDung = ''; setMsg('Vui lòng nhập mã ưu đãi.', 'bad'); tinh(); return; }
    const btn = $('[data-voucher-apply]'); btn.disabled = true;
    try {
      const res = await fetch(form.dataset.maUrl, { method: 'POST', body: new FormData(form), credentials: 'same-origin' });
      const d = await res.json().catch(() => null);
      if (!d) throw new Error();
      giam = d.hopLe ? d.soTienGiam : 0; daApDung = d.hopLe ? ma : '';
      setMsg(d.hopLe ? `${d.thongBao} Giảm ${money(d.soTienGiam)}.` : d.thongBao, d.hopLe ? 'ok' : 'bad');
    } catch { giam = 0; daApDung = ''; setMsg('Chưa kiểm tra được mã, vui lòng thử lại.', 'bad'); }
    finally { btn.disabled = false; tinh(); }
  };
  $('[data-voucher-apply]').addEventListener('click', apDung);
  code.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); apDung(); } });
  code.addEventListener('input', () => { if (code.value.trim() !== daApDung) { giam = 0; daApDung = ''; setMsg(''); tinh(); } });
  rows.forEach(r => r.addEventListener('input', () => { tinh(); if (daApDung) { clearTimeout(timer); timer = setTimeout(apDung, 450); } }));
  tinh();
  if (code.value.trim()) apDung();   // quay lại form sau khi có lỗi: tính lại giảm giá
})();
