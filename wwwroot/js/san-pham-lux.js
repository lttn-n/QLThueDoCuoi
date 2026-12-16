(() => {
    'use strict';

    // 1. Chia sẻ mẫu váy (icon góc phải tiêu đề)
    const shareBtn = document.querySelector('[data-share-product]');
    if (shareBtn) {
        shareBtn.addEventListener('click', async () => {
            const url = window.location.href;
            if (navigator.share) {
                try { await navigator.share({ title: document.title, url }); return; } catch {}
            }
            await navigator.clipboard?.writeText(url);
            shareBtn.classList.add('is-copied');
            const tip = shareBtn.querySelector('[data-share-tip]');
            if (tip) tip.hidden = false;
            setTimeout(() => {
                shareBtn.classList.remove('is-copied');
                if (tip) tip.hidden = true;
            }, 1800);
        });
    }

    // 2. Tư vấn chọn Size thông minh + Bảng số đo chuẩn Nam / Nữ
    const sizeBtn = document.querySelector('[data-open-size-advisor]');
    if (sizeBtn) {
        const dlg = document.createElement('dialog');
        dlg.className = 'lux-modal';
        dlg.innerHTML = `
            <div class="lux-modal-head"><h2>Tư vấn chọn Size &amp; Bảng số đo</h2><button type="button" class="lux-modal-close" data-lux-close>×</button></div>
            <div class="lux-modal-body">
                <div class="tabs" style="margin:0 0 8px;">
                    <button type="button" class="is-active" data-sa-tab="calc">Tính theo số đo</button>
                    <button type="button" data-sa-tab="nu">Bảng size Nữ (Váy / Áo dài)</button>
                    <button type="button" data-sa-tab="nam">Bảng size Nam (Vest)</button>
                </div>
                <div data-sa-pane="calc">
                    <div class="form-grid">
                        <div class="field"><label>Chiều cao (cm)</label><input type="number" id="sa-h" min="140" max="200" value="160" /></div>
                        <div class="field"><label>Cân nặng (kg)</label><input type="number" id="sa-w" min="35" max="120" value="50" /></div>
                        <div class="field full"><label>Vòng eo (cm - tùy chọn)</label><input type="number" id="sa-waist" min="50" max="110" value="66" /></div>
                    </div>
                    <div id="sa-res" style="margin-top:12px;padding:14px;border-radius:12px;background:rgba(184,145,100,.12);font-weight:600;"></div>
                </div>
                <div data-sa-pane="nu" hidden>
                    <div class="table-wrap"><table>
                        <thead><tr><th>Size</th><th>Chiều cao</th><th>Cân nặng</th><th>Ngực</th><th>Eo</th></tr></thead>
                        <tbody>
                            <tr><td><b>S</b></td><td>150 – 160 cm</td><td>42 – 47 kg</td><td>78 – 82 cm</td><td>60 – 64 cm</td></tr>
                            <tr><td><b>M</b></td><td>155 – 165 cm</td><td>48 – 55 kg</td><td>83 – 87 cm</td><td>65 – 70 cm</td></tr>
                            <tr><td><b>L</b></td><td>160 – 170 cm</td><td>56 – 64 kg</td><td>88 – 92 cm</td><td>71 – 77 cm</td></tr>
                            <tr><td><b>XL</b></td><td>165 – 175 cm</td><td>65 – 74 kg</td><td>93 – 98 cm</td><td>78 – 84 cm</td></tr>
                        </tbody>
                    </table></div>
                </div>
                <div data-sa-pane="nam" hidden>
                    <div class="table-wrap"><table>
                        <thead><tr><th>Size</th><th>Chiều cao</th><th>Cân nặng</th><th>Vai</th><th>Ngực</th></tr></thead>
                        <tbody>
                            <tr><td><b>S</b></td><td>162 – 168 cm</td><td>52 – 59 kg</td><td>42 – 43 cm</td><td>88 – 92 cm</td></tr>
                            <tr><td><b>M</b></td><td>168 – 174 cm</td><td>60 – 67 kg</td><td>44 – 45 cm</td><td>93 – 97 cm</td></tr>
                            <tr><td><b>L</b></td><td>173 – 180 cm</td><td>68 – 76 kg</td><td>46 – 47 cm</td><td>98 – 102 cm</td></tr>
                            <tr><td><b>XL</b></td><td>178 – 186 cm</td><td>77 – 86 kg</td><td>48 – 50 cm</td><td>103 – 108 cm</td></tr>
                        </tbody>
                    </table></div>
                </div>
            </div>`;
        document.body.appendChild(dlg);
        dlg.addEventListener('click', e => { if (e.target === dlg || e.target.closest('[data-lux-close]')) dlg.close(); });
        dlg.querySelectorAll('[data-sa-tab]').forEach(t => t.addEventListener('click', () => {
            const k = t.dataset.saTab;
            dlg.querySelectorAll('[data-sa-tab]').forEach(b => b.classList.toggle('is-active', b === t));
            dlg.querySelectorAll('[data-sa-pane]').forEach(p => { p.hidden = p.dataset.saPane !== k; });
        }));
        const calc = () => {
            const w = Number(dlg.querySelector('#sa-w').value) || 50;
            const waist = Number(dlg.querySelector('#sa-waist').value) || 66;
            let sz = 'M';
            if (w < 47 && waist <= 63) sz = 'S';
            else if (w <= 55 && waist <= 70) sz = 'M';
            else if (w <= 64 && waist <= 78) sz = 'L';
            else sz = 'XL';
            dlg.querySelector('#sa-res').innerHTML = `Gợi ý size phù hợp nhất với bạn: <strong style="font-size:18px;color:var(--lux-gold-dark);">Size ${sz}</strong> (Dragneel miễn phí chỉnh sửa eo/chiều dài theo số đo khi thử đồ).`;
        };
        dlg.querySelectorAll('input').forEach(i => i.addEventListener('input', calc));
        sizeBtn.addEventListener('click', () => { calc(); dlg.showModal(); });
    }

    // 2b. Số lượng bộ còn sẵn theo từng Size
    const stockEl = document.getElementById('lux-size-stock');
    if (stockEl) {
        const spId = stockEl.dataset.stockProduct;
        let stockMap = null;
        fetch('/SanPham/SoLuongTheoSize/' + spId)
            .then(r => r.ok ? r.json() : {})
            .then(map => {
                stockMap = map;
                const active = document.querySelector('[data-size-group] button[aria-pressed="true"], [data-size-group] button.is-active');
                if (active) showStock(active.textContent.trim());
            })
            .catch(() => {});
        const showStock = sz => {
            if (!stockMap || stockMap[sz] === undefined) return;
            const n = stockMap[sz];
            stockEl.textContent = n > 0 ? `Size ${sz}: Còn ${n} bộ sẵn sàng tại kho` : `Size ${sz}: Tạm hết bộ sẵn sàng`;
        };
        document.querySelectorAll('[data-size-group] button').forEach(b => b.addEventListener('click', () => showStock(b.textContent.trim())));
    }

    // 3. Lịch trống trực quan theo tháng
    const calEl = document.getElementById('lux-avail-cal');
    if (calEl) {
        const spId = calEl.dataset.calProduct;
        let cur = new Date();
        const renderCal = async () => {
            const y = cur.getFullYear(), m = cur.getMonth() + 1;
            calEl.querySelector('[data-cal-title]').textContent = `Tháng ${m}/${y}`;
            const res = await fetch(`/SanPham/LichTrong/${spId}?thang=${m}&nam=${y}`);
            const data = await res.json();
            const busy = new Set(data.ngayBan || []);
            const first = new Date(y, m - 1, 1);
            const days = new Date(y, m, 0).getDate();
            const offset = (first.getDay() + 6) % 7;
            let html = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'].map(d => `<span class="lux-cal-dow">${d}</span>`).join('');
            for (let i = 0; i < offset; i++) html += '<span></span>';
            for (let d = 1; d <= days; d++) {
                const iso = `${y}-${String(m).padStart(2, '0')}-${String(d).padStart(2, '0')}`;
                html += `<span class="lux-cal-day ${busy.has(iso) ? 'is-busy' : 'is-free'}" title="${busy.has(iso) ? 'Đã có lịch giữ' : 'Còn trống'}">${d}</span>`;
            }
            calEl.querySelector('[data-cal-grid]').innerHTML = html;
        };
        calEl.querySelector('[data-cal-prev]').addEventListener('click', () => { cur.setMonth(cur.getMonth() - 1); renderCal(); });
        calEl.querySelector('[data-cal-next]').addEventListener('click', () => { cur.setMonth(cur.getMonth() + 1); renderCal(); });
        renderCal();
    }

    // 4. Đánh giá & Feedback sản phẩm + Bộ lọc theo sao
    const revEl = document.getElementById('lux-reviews');
    if (revEl) {
        const spId = revEl.dataset.reviewProduct;
        const listEl = document.getElementById('lux-review-list');
        let allRows = [];
        let activeStar = 'ALL';

        const renderReviews = () => {
            const filtered = activeStar === 'ALL' ? allRows : allRows.filter(r => String(r.soSao) === activeStar);
            if (!filtered.length) {
                listEl.innerHTML = '<p style="opacity:.75;font-size:13px;">Chưa có đánh giá nào thuộc mức sao này.</p>';
                return;
            }
            listEl.innerHTML = filtered.map(r => `
                <div class="lux-review-item">
                    <div style="display:flex;justify-content:space-between;gap:8px;">
                        <strong>${r.hoTen}</strong>
                        <span style="color:#d4af70;">${'★'.repeat(r.soSao)}${'☆'.repeat(5 - r.soSao)}</span>
                    </div>
                    <p style="margin:4px 0 2px;font-size:14px;">${r.noiDung}</p>
                    <small style="opacity:.7;">${r.ngay}</small>
                </div>`).join('');
        };

        const loadReviews = async () => {
            try {
                allRows = await fetch(`/SanPham/DanhGia/${spId}`).then(r => r.json());
                renderReviews();
            } catch { listEl.innerHTML = ''; }
        };
        loadReviews();

        revEl.querySelectorAll('[data-rev-star]').forEach(btn => btn.addEventListener('click', () => {
            activeStar = btn.dataset.revStar;
            revEl.querySelectorAll('[data-rev-star]').forEach(b => b.classList.toggle('is-active', b === btn));
            renderReviews();
        }));

        const form = document.getElementById('lux-review-form');
        if (form) {
            form.addEventListener('submit', async e => {
                e.preventDefault();
                const fd = new FormData(form);
                fd.append('maSanPham', spId);
                const res = await fetch('/SanPham/GuiDanhGia', { method: 'POST', body: fd });
                if (res.ok) { form.reset(); loadReviews(); }
            });
        }
    }

})();
