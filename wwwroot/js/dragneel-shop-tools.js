(() => {
    'use strict';

    // 1. Lightbox phóng to ảnh ở trang Chi tiết sản phẩm
    const detailPhotos = document.querySelectorAll('.gallery-main, .dragneel-detail-photo img, .pd-main img');
    if (detailPhotos.length > 0) {
        const lb = document.createElement('dialog');
        lb.className = 'lux-modal lux-lightbox';
        lb.innerHTML = '<div class="lux-modal-head"><h2>Xem chi tiết trang phục</h2><button type="button" class="lux-modal-close" data-lux-close>×</button></div><div class="lux-modal-body" style="padding:12px;text-align:center;"><img id="lux-lb-img" alt="Phóng to trang phục" style="max-height:78vh;margin:auto;border-radius:14px;object-fit:contain;" /></div>';
        document.body.appendChild(lb);
        lb.addEventListener('click', e => { if (e.target === lb || e.target.closest('[data-lux-close]')) lb.close(); });
        detailPhotos.forEach(img => {
            img.style.cursor = 'zoom-in';
            img.title = 'Bấm để phóng to';
            img.addEventListener('click', () => {
                lb.querySelector('#lux-lb-img').src = img.src;
                lb.showModal();
            });
        });
    }

    // 2. Bộ lọc nhanh & Đổi số cột ở trang Sản phẩm
    const grid = document.querySelector('.dragneel-product-grid');
    if (grid) {
        const priceSelect = document.querySelector('select[data-filter="price"]');
        document.querySelectorAll('[data-qf-price]').forEach(btn => btn.addEventListener('click', () => {
            if (!priceSelect) return;
            const active = btn.classList.toggle('is-active');
            document.querySelectorAll('[data-qf-price]').forEach(b => { if (b !== btn) b.classList.remove('is-active'); });
            priceSelect.value = active ? btn.dataset.qfPrice : '';
            priceSelect.dispatchEvent(new Event('change', { bubbles: true }));
        }));

        const saleBtn = document.querySelector('[data-qf-sale]');
        if (saleBtn) {
            saleBtn.addEventListener('click', () => {
                const on = saleBtn.classList.toggle('is-active');
                grid.querySelectorAll('[data-product-card]').forEach(c => {
                    const hasSale = !!c.querySelector('.price s');
                    c.style.display = (!on || hasSale) ? '' : 'none';
                });
            });
        }

        document.querySelectorAll('[data-grid-cols]').forEach(btn => btn.addEventListener('click', () => {
            const cols = btn.dataset.gridCols;
            document.querySelectorAll('[data-grid-cols]').forEach(b => b.classList.toggle('is-active', b === btn));
            grid.style.gridTemplateColumns = cols === '2' ? 'repeat(2, minmax(0, 1fr))' : '';
        }));
    }

    // 3. So sánh 2 mẫu váy (Compare Modal)
    const cmpBtn = document.querySelector('[data-open-compare]');
    if (cmpBtn && grid) {
        const cmpDlg = document.createElement('dialog');
        cmpDlg.className = 'lux-modal';
        document.body.appendChild(cmpDlg);
        cmpDlg.addEventListener('click', e => { if (e.target === cmpDlg || e.target.closest('[data-lux-close]')) cmpDlg.close(); });

        cmpBtn.addEventListener('click', async () => {
            const items = [...grid.querySelectorAll('[data-product-card]')].filter(c => !c.hidden && c.style.display !== 'none').slice(0, 16).map(c => {
                const link = c.querySelector('h3 a');
                const m = link?.getAttribute('href')?.match(/\/(\d+)$/);
                return m ? { id: m[1], name: link.textContent.trim() } : null;
            }).filter(Boolean);
            if (items.length < 2) return;

            const opts = items.map(x => `<option value="${x.id}">${x.name}</option>`).join('');
            cmpDlg.innerHTML = `
                <div class="lux-modal-head"><h2>So sánh trang phục</h2><button type="button" class="lux-modal-close" data-lux-close>×</button></div>
                <div class="lux-modal-body">
                    <div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;">
                        <select id="lux-cmp-a" style="padding:10px;border-radius:10px;border:1px solid rgba(140,107,72,.35);">${opts}</select>
                        <select id="lux-cmp-b" style="padding:10px;border-radius:10px;border:1px solid rgba(140,107,72,.35);">${opts}</select>
                    </div>
                    <div id="lux-cmp-result">Đang tải...</div>
                </div>`;
            const selA = cmpDlg.querySelector('#lux-cmp-a');
            const selB = cmpDlg.querySelector('#lux-cmp-b');
            selB.selectedIndex = 1;
            const loadCmp = async () => {
                const [a, b] = await Promise.all([
                    fetch('/SanPham/ChiTietNhanh/' + selA.value).then(r => r.json()),
                    fetch('/SanPham/ChiTietNhanh/' + selB.value).then(r => r.json())
                ]);
                const fmt = n => new Intl.NumberFormat('vi-VN').format(n) + '₫';
                cmpDlg.querySelector('#lux-cmp-result').innerHTML = `
                    <div class="table-wrap"><table>
                        <thead><tr><th>Tiêu chí</th><th>${a.ten}</th><th>${b.ten}</th></tr></thead>
                        <tbody>
                            <tr><td>Ảnh</td><td><img src="${a.anh}" style="width:72px;height:96px;object-fit:cover;border-radius:8px;" /></td><td><img src="${b.anh}" style="width:72px;height:96px;object-fit:cover;border-radius:8px;" /></td></tr>
                            <tr><td>Loại</td><td>${a.loai}</td><td>${b.loai}</td></tr>
                            <tr><td>Giá thuê gói</td><td><b>${fmt(a.giaThue)}</b> / ${a.soNgayGoi} ngày</td><td><b>${fmt(b.giaThue)}</b> / ${b.soNgayGoi} ngày</td></tr>
                            <tr><td>Tiền cọc</td><td>${fmt(a.tienCoc)}</td><td>${fmt(b.tienCoc)}</td></tr>
                            <tr><td>Màu sắc</td><td>${a.mauSac}</td><td>${b.mauSac}</td></tr>
                            <tr><td>Chất liệu</td><td>${a.chatLieu || '—'}</td><td>${b.chatLieu || '—'}</td></tr>
                            <tr><td>Size hiện có</td><td>${(a.sizes || []).join(', ')}</td><td>${(b.sizes || []).join(', ')}</td></tr>
                        </tbody>
                    </table></div>`;
            };
            selA.addEventListener('change', loadCmp);
            selB.addEventListener('change', loadCmp);
            cmpDlg.showModal();
            loadCmp();
        });
    }

    // 4. Đặt lịch thử đồ dạng Form Modal giữa web (nền blur)
    const bookDlg = document.createElement('dialog');
    bookDlg.className = 'lux-modal';
    bookDlg.id = 'lux-booking-modal';
    document.body.appendChild(bookDlg);
    bookDlg.addEventListener('click', e => {
        if (e.target === bookDlg || e.target.closest('[data-lux-close]')) bookDlg.close();
    });

    document.addEventListener('click', async e => {
        const a = e.target.closest('a[href*="/LichHen/Create"]');
        if (!a) return;
        e.preventDefault();
        const url = new URL(a.href, window.location.origin);
        const maSp = url.searchParams.get('maSanPham') || '';
        const q = maSp ? ('?maSanPham=' + encodeURIComponent(maSp)) : '';
        bookDlg.innerHTML = '<div class="lux-modal-head"><h2>Đang tải form đặt lịch...</h2><button type="button" class="lux-modal-close" data-lux-close>×</button></div><div class="lux-modal-body"><p>Vui lòng chờ...</p></div>';
        bookDlg.showModal();
        try {
            const res = await fetch('/LichHen/CreateModal' + q, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
            if (res.redirected && res.url.includes('/TaiKhoan/Login')) {
                bookDlg.close();
                window.location.href = res.url;
                return;
            }
            if (!res.ok) throw new Error();
            bookDlg.innerHTML = await res.text();
        } catch {
            bookDlg.close();
            window.location.href = a.href;
        }
    });
})();

// 5. Tìm kiếm gợi ý trực tiếp trên Header (Live Search Dropdown)
(() => {
    const inp = document.getElementById('dragneel-search');
    const form = inp?.closest('form');
    if (!inp || !form) return;

    const box = document.createElement('div');
    box.className = 'lux-live-search';
    box.hidden = true;
    form.appendChild(box);

    let timer = null;
    inp.addEventListener('input', () => {
        clearTimeout(timer);
        const q = inp.value.trim();
        if (q.length < 2) { box.hidden = true; return; }
        timer = setTimeout(async () => {
            try {
                const items = await fetch('/SanPham/TimKiemNhanh?q=' + encodeURIComponent(q)).then(r => r.json());
                if (!items.length) {
                    box.innerHTML = '<div style="padding:12px;font-size:13px;opacity:.75;">Không tìm thấy mẫu phù hợp.</div>';
                } else {
                    const fmt = n => new Intl.NumberFormat('vi-VN').format(n) + '₫';
                    box.innerHTML = items.map(x => `
                        <a class="lux-ls-item" href="/SanPham/Details/${x.id}">
                            <img src="${x.anh}" alt="" />
                            <div><b>${x.ten}</b><small>${x.loai} · ${fmt(x.gia)}</small></div>
                        </a>`).join('');
                }
                box.hidden = false;
            } catch { box.hidden = true; }
        }, 220);
    });

    document.addEventListener('click', e => {
        if (!form.contains(e.target)) box.hidden = true;
    });
})();
