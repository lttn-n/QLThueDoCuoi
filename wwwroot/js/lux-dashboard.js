(() => {
    'use strict';

    // 1. Tự động gắn Pill Badges màu sắc cho các ô trạng thái trong bảng Dashboard
    const rules = [
        { cls: 'green', keys: ['hoàn tất', 'hoàn thành', 'đã giao thành công', 'đã thu hồi', 'đã đổi xong', 'thành công', 'hoạt động', 'sẵn sàng'] },
        { cls: 'blue', keys: ['đang đi giao', 'đang đi thu hồi', 'đang đi đổi', 'đang thực hiện', 'đã xác nhận'] },
        { cls: 'gold', keys: ['đang thuê', 'đang giặt'] },
        { cls: 'amber', keys: ['chờ xác nhận', 'chờ vận chuyển nhận', 'chưa nhận giao', 'chưa đi thu hồi', 'chờ đi đổi', 'chờ xử lý'] },
        { cls: 'red', keys: ['đã hủy', 'thất bại', 'quá hạn', 'hư hỏng', 'mất', 'ngưng thuê'] }
    ];

    document.querySelectorAll('table td').forEach(td => {
        if (td.querySelector('a, button, form, input, select, .lux-badge, .status')) return;
        const txt = td.textContent.trim();
        if (!txt || txt.length > 48) return;
        const lower = txt.toLowerCase();
        const match = rules.find(r => r.keys.some(k => lower.includes(k)));
        if (match) {
            td.innerHTML = `<span class="lux-badge ${match.cls}">${txt}</span>`;
        }
    });

    // 2. Tab lọc nhanh cho Vận chuyển (GiaoHang / ThuHoi)
    const tabs = [...document.querySelectorAll('[data-vc-filter]')];
    const rows = [...document.querySelectorAll('[data-vc-row]')];
    if (tabs.length > 0 && rows.length > 0) {
        tabs.forEach(t => t.addEventListener('click', () => {
            tabs.forEach(x => x.classList.toggle('is-active', x === t));
            const f = t.dataset.vcFilter;
            rows.forEach(r => {
                r.hidden = !(f === 'ALL' || r.dataset.vcRow === f);
            });
        }));
    }

    // 3. Hiển thị thông báo thành công / lỗi dạng Popup nhỏ giữa màn hình
    const alertEl = document.querySelector('.my-success, .my-error');
    if (alertEl) {
        const isErr = alertEl.classList.contains('my-error');
        const msg = alertEl.textContent.trim();
        alertEl.style.display = 'none';
        const dlg = document.createElement('dialog');
        dlg.className = 'lux-modal lux-alert-modal';
        dlg.innerHTML = `
            <div class="lux-modal-head">
                <h2>${isErr ? 'Thông báo lỗi' : 'Thành công'}</h2>
                <button type="button" class="lux-modal-close" data-lux-close>×</button>
            </div>
            <div class="lux-modal-body" style="text-align:center;padding:24px;">
                <div class="lux-alert-icon ${isErr ? 'is-err' : 'is-ok'}">${isErr ? '!' : '✓'}</div>
                <p style="margin:8px 0 18px;font-size:15px;font-weight:600;">${msg}</p>
                <button type="button" class="btn primary" data-lux-close style="margin:auto;">Đóng</button>
            </div>`;
        document.body.appendChild(dlg);
        dlg.addEventListener('click', e => { if (e.target === dlg || e.target.closest('[data-lux-close]')) dlg.close(); });
        dlg.showModal();
    }
})();

// 4. Badge đếm đơn cần xử lý trên Sidebar + Tự động làm mới mỗi 30 giây cho Nhân viên & Vận chuyển
(() => {
    const path = window.location.pathname.toLowerCase();
    const isNv = path.startsWith('/nhanvien');
    const isVc = path.startsWith('/vanchuyen');
    if (!isNv && !isVc) return;

    const setBadge = (hrefPart, count) => {
        const link = document.querySelector(`.admin-sidebar a.nav-item[href*="${hrefPart}"]`);
        if (!link) return;
        let b = link.querySelector('.lux-nav-badge');
        if (!b) {
            b = document.createElement('span');
            b.className = 'lux-nav-badge';
            link.style.justifyContent = 'space-between';
            link.appendChild(b);
        }
        b.textContent = count;
        b.hidden = !(count > 0);
    };

    let prevTotal = null;
    const poll = async () => {
        try {
            const url = isNv ? '/NhanVien/Home/DemChoXuLy' : '/VanChuyen/Home/DemChoXuLy';
            const d = await fetch(url).then(r => r.ok ? r.json() : null);
            if (!d) return;
            let total = 0;
            if (isNv) {
                total = (d.choDuyet || 0) + (d.doiHang || 0);
                setBadge('/NhanVien/DonThue', total);
            } else {
                setBadge('/DonVanChuyen/GiaoHang', d.choGiao || 0);
                setBadge('/DonVanChuyen/ThuHoi', d.choThuHoi || 0);
                setBadge('/DonVanChuyen/DoiHang', d.doiHang || 0);
                total = (d.choGiao || 0) + (d.choThuHoi || 0) + (d.doiHang || 0);
            }
            if (prevTotal !== null && total > prevTotal) {
                const t = document.createElement('div');
                t.className = 'lux-live-toast';
                t.textContent = '✦ Có đơn hàng / yêu cầu mới cần xử lý!';
                document.body.appendChild(t);
                setTimeout(() => t.remove(), 4000);
            }
            prevTotal = total;
        } catch {}
    };
    poll();
    setInterval(poll, 30000);
})();
