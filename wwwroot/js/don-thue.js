(() => {
  'use strict';
  // Lọc danh sách theo trạng thái.
  const tabs = [...document.querySelectorAll('[data-dt-filter]')];
  const cards = [...document.querySelectorAll('[data-dt-card]')];
  const none = document.querySelector('.dt-no-results');
  tabs.forEach(t => t.addEventListener('click', () => {
    tabs.forEach(x => x.classList.toggle('is-active', x === t));
    const f = t.dataset.dtFilter; let n = 0;
    cards.forEach(c => { const ok = f === 'ALL' || c.dataset.group === f; c.hidden = !ok; if (ok) n++; });
    if (none) none.hidden = n > 0;
  }));

  // Cửa sổ giữa màn hình: thông tin đơn -> chọn lý do -> hủy.
  const show = (dlg, step) => {
    dlg.querySelectorAll('[data-step]').forEach(s => { s.hidden = s.dataset.step !== step; });
    dlg.querySelector('.dt-modal-box').scrollTop = 0;
  };
  document.querySelectorAll('dialog[data-huy]').forEach(dlg => {
    dlg.addEventListener('click', e => { if (e.target === dlg) dlg.close(); });      // bấm nền mờ để đóng
    dlg.querySelectorAll('[data-close]').forEach(b => b.addEventListener('click', () => dlg.close()));
    dlg.querySelectorAll('[data-go]').forEach(b => b.addEventListener('click', () => show(dlg, b.dataset.go)));
    dlg.addEventListener('close', () => { document.documentElement.classList.remove('dt-lock'); show(dlg, 'info'); });
    const form = dlg.querySelector('[data-reason-form]'); if (!form) return;
    const btn = form.querySelector('[data-submit-cancel]');
    const other = form.querySelector('[data-other]'), text = form.querySelector('[data-other-text]');
    const sync = () => {
      const pick = form.querySelector('input[name=lyDo]:checked');
      text.hidden = !(pick && pick === other);
      if (!text.hidden && document.activeElement !== text) text.focus();
      const ok = !!pick && (pick !== other || text.value.trim().length > 0);
      btn.disabled = !ok; btn.classList.toggle('is-ready', ok);          // chọn xong nút mới sáng đỏ nhạt
    };
    form.addEventListener('change', sync); text.addEventListener('input', sync);
    form.addEventListener('submit', e => { sync(); if (btn.disabled) e.preventDefault(); });
  });
  document.querySelectorAll('[data-open-huy]').forEach(b => b.addEventListener('click', () => {
    const dlg = document.getElementById(b.dataset.openHuy); if (!dlg) return;
    show(dlg, 'info'); dlg.showModal(); document.documentElement.classList.add('dt-lock');
  }));

  // Modal chi tiết đơn hàng giữa màn hình (nền blur + lộ trình vận chuyển)
  const detailModal = document.getElementById('dt-detail-modal');
  if (detailModal) {
    detailModal.addEventListener('click', e => {
      if (e.target === detailModal || e.target.closest('[data-lux-close]')) detailModal.close();
    });
    detailModal.addEventListener('close', () => {
      document.documentElement.classList.remove('dt-lock');
    });
    document.querySelectorAll('[data-open-detail]').forEach(btn => btn.addEventListener('click', async () => {
      const id = btn.dataset.openDetail;
      detailModal.innerHTML = '<div class="lux-modal-head"><h2>Đang tải đơn #' + id + '...</h2><button type="button" class="lux-modal-close" data-lux-close>×</button></div><div class="lux-modal-body"><p>Vui lòng chờ trong giây lát...</p></div>';
      detailModal.showModal();
      document.documentElement.classList.add('dt-lock');
      try {
        const res = await fetch('/DonThue/ChiTietModal/' + encodeURIComponent(id), { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
        if (!res.ok) throw new Error();
        detailModal.innerHTML = await res.text();
      } catch {
        detailModal.innerHTML = '<div class="lux-modal-head"><h2>Không tải được đơn #' + id + '</h2><button type="button" class="lux-modal-close" data-lux-close>×</button></div><div class="lux-modal-body"><p>Vui lòng thử lại hoặc mở <a href="/DonThue/Details/' + id + '">trang chi tiết</a>.</p></div>';
      }
    }));
  }
})();
