(() => {
  const root = document.getElementById('sp-root');
  if (!root) return;
  const GRACE = 30000;                                   // đóng form QR mà chưa thấy tiền: đợi 30 giây rồi chuyển sang thất bại
  const ttl = Number(root.dataset.ttl || 900) * 1000;    // thời hạn mã QR
  const KEY = 'sepay-pay-' + root.dataset.ma;
  const $ = (sel) => root.querySelector(sel);
  const field = (name) => root.querySelector('[data-f="' + name + '"]');
  const qrCard = $('[data-view="qr"]'), receipt = $('[data-view="receipt"]');

  let paid = root.dataset.paid === '1';
  const info = { ref: root.dataset.ref || '', at: root.dataset.paidAt || '' };
  const read = () => { try { return JSON.parse(sessionStorage.getItem(KEY)) || {}; } catch { return {}; } };
  let st = read();
  const save = () => { try { sessionStorage.setItem(KEY, JSON.stringify(st)); } catch { } };
  if (!st.start) { st.start = Date.now(); save(); }

  const two = (n) => String(n).padStart(2, '0');
  const fmt = (ts) => { const d = new Date(ts); return two(d.getDate()) + '/' + two(d.getMonth() + 1) + '/' + d.getFullYear() + ' ' + two(d.getHours()) + ':' + two(d.getMinutes()) + ':' + two(d.getSeconds()); };

  function current() {
    if (paid) return 'success';
    const now = Date.now();
    if (st.closedAt) return now - st.closedAt >= GRACE ? 'failed' : 'processing';
    return now - st.start >= ttl ? 'failed' : 'qr';
  }

  function paint() {
    const v = current(), now = Date.now();
    document.documentElement.style.overflow = 'hidden';
    if (v === 'qr') {
      qrCard.hidden = false; receipt.hidden = true;
      const left = Math.max(0, Math.ceil((st.start + ttl - now) / 1000));
      field('mm').textContent = two(Math.floor(left / 60)); field('ss').textContent = two(left % 60);
      return;
    }
    qrCard.hidden = true; receipt.hidden = false;
    receipt.dataset.tone = v;
    root.querySelectorAll('[data-tone-only]').forEach((el) => { el.hidden = !el.dataset.toneOnly.split(' ').includes(v); });
    const expired = !st.closedAt && now - st.start >= ttl;
    field('title').textContent = { processing: 'GIAO DỊCH ĐANG XỬ LÝ!', failed: 'GIAO DỊCH THẤT BẠI!', success: 'GIAO DỊCH THÀNH CÔNG!' }[v];
    if (v === 'processing') {
      const left = Math.max(0, Math.ceil((st.closedAt + GRACE - now) / 1000));
      field('status').textContent = 'Giao dịch đang được xử lý... Vui lòng đợi khoảng ' + left + ' giây!';
    } else if (v === 'failed') {
      field('status').textContent = (expired ? 'Mã QR đã hết hạn. ' : 'Chưa nhận được tiền cọc. ') + 'Nếu bạn đã chuyển khoản, hãy liên hệ cửa hàng kèm mã đơn #' + root.dataset.ma + '.';
    } else {
      field('status').textContent = 'Giao dịch thành công. Cảm ơn bạn đã đặt cọc!';
    }
    field('ref').textContent = (v === 'success' && info.ref) ? info.ref : root.dataset.reference;
    field('started').textContent = v === 'success' ? root.dataset.ordered : fmt(st.start);
    field('paidat').textContent = v === 'success' ? info.at : '';
  }

  // Đóng form QR -> sang biên lai "đang xử lý"; Thực hiện giao dịch khác -> mở lại form QR với đồng hồ mới
  root.addEventListener('click', (e) => {
    const act = e.target.closest('[data-act]')?.dataset.act;
    if (act === 'close') { st.closedAt = Date.now(); save(); paint(); }
    if (act === 'retry') {   // huỷ đơn chưa trả tiền, trả món về giỏ rồi về form xác nhận đơn để làm lại
      e.target.closest('[data-act]').disabled = true;
      try { sessionStorage.removeItem(KEY); } catch { }
      document.getElementById('sp-redo').submit();
    }
    const copy = e.target.closest('[data-copy]');
    if (copy) navigator.clipboard?.writeText(copy.dataset.copy).then(() => {
      const old = copy.textContent; copy.textContent = 'Đã chép'; setTimeout(() => { copy.textContent = old; }, 1400);
    }).catch(() => { });
  });
  document.addEventListener('keydown', (e) => { if (e.key === 'Escape' && current() === 'qr') { st.closedAt = Date.now(); save(); paint(); } });

  // SePay báo tiền vào -> hỏi server mỗi 3 giây, thấy cọc là chuyển ngay sang thành công (kể cả khi đang ở form thất bại)
  async function poll() {
    if (paid) return;
    if (!document.hidden) {
      try {
        const r = await fetch(root.dataset.poll, { cache: 'no-store', credentials: 'same-origin', headers: { Accept: 'application/json' } });
        if (r.ok) {
          const j = await r.json();
          if (j.daCoc) { paid = true; info.ref = j.ma || ''; info.at = j.ngay || ''; try { sessionStorage.removeItem(KEY); } catch { } paint(); return; }
        }
      } catch { /* thử lại ở lần sau */ }
    }
    setTimeout(poll, 3000);
  }

  paint();
  setInterval(paint, 250);
  setTimeout(poll, 1500);
})();
