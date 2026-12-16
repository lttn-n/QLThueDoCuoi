(() => {
    'use strict';
    const dlg = document.getElementById('lux-quick-view');
    if (!dlg) return;

    const money = n => new Intl.NumberFormat('vi-VN').format(n) + '₫';
    const esc = s => (s || '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

    dlg.addEventListener('click', e => {
        if (e.target === dlg || e.target.closest('[data-lux-close]')) dlg.close();
    });

    document.addEventListener('click', async e => {
        const btn = e.target.closest('[data-quick-view]');
        if (!btn) return;
        e.preventDefault();
        const id = btn.dataset.quickView;
        dlg.innerHTML = '<div class="lux-modal-head"><h2>Đang tải...</h2><button type="button" class="lux-modal-close" data-lux-close>×</button></div><div class="lux-modal-body"><p>Vui lòng chờ trong giây lát...</p></div>';
        dlg.showModal();

        try {
            const res = await fetch('/SanPham/ChiTietNhanh/' + encodeURIComponent(id));
            if (!res.ok) throw new Error();
            const d = await res.json();
            const sizes = (d.sizes || []).map(s => '<span class="lux-size-chip">' + esc(s) + '</span>').join('');
            dlg.innerHTML = `
                <div class="lux-modal-head">
                    <div><span class="eyebrow" style="margin-bottom:2px;">${esc(d.loai)}</span><h2>${esc(d.ten)}</h2></div>
                    <button type="button" class="lux-modal-close" data-lux-close aria-label="Đóng">×</button>
                </div>
                <div class="lux-modal-body">
                    <div class="lux-qv-grid">
                        <img class="lux-qv-img" src="${esc(d.anh || '')}" alt="${esc(d.ten)}" />
                        <div class="lux-qv-copy">
                            <div class="lux-qv-price">${d.giaGoc ? '<s>' + money(d.giaGoc) + '</s> ' : ''}<strong>${money(d.giaThue)}</strong> <small>/ gói ${d.soNgayGoi} ngày</small></div>
                            <p class="lux-qv-meta">Tiền cọc: <b>${money(d.tienCoc)}</b> · Màu sắc: <b>${esc(d.mauSac)}</b>${d.chatLieu ? ' · Chất liệu: <b>' + esc(d.chatLieu) + '</b>' : ''}</p>
                            ${sizes ? '<div class="lux-qv-sizes"><span>Size hiện có:</span><div>' + sizes + '</div></div>' : ''}
                            <p class="lux-qv-desc">${esc(d.moTa || 'Thiết kế tinh tế dành riêng cho ngày trọng đại tại Dragneel.')}</p>
                            <div class="lux-qv-actions">
                                <a class="btn primary" href="/SanPham/Details/${d.id}#dat-thue">Chọn ngày &amp; Thuê ngay</a>
                                <a class="btn" href="/LichHen/Create?maSanPham=${d.id}">Đặt lịch thử đồ</a>
                            </div>
                        </div>
                    </div>
                </div>`;
        } catch {
            dlg.innerHTML = '<div class="lux-modal-head"><h2>Không tải được sản phẩm</h2><button type="button" class="lux-modal-close" data-lux-close>×</button></div><div class="lux-modal-body"><p>Vui lòng thử lại sau.</p></div>';
        }
    });
})();
