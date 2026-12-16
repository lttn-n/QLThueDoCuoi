(() => {
    'use strict';

    // 1. Header elevation khi cuộn
    const header = document.querySelector('.dragneel-header');
    if (header) {
        const onScroll = () => header.classList.toggle('is-scrolled', window.scrollY > 20);
        window.addEventListener('scroll', onScroll, { passive: true });
        onScroll();
    }

    // 2. Scroll-reveal mượt với độ trễ nối tiếp (stagger)
    if (!window.matchMedia('(prefers-reduced-motion: reduce)').matches && 'IntersectionObserver' in window) {
        const targets = document.querySelectorAll(
            '.dragneel-stat, .dragneel-category-item, .dragneel-process ol li, .diem-card, .diem-promo-card, .df-collection-card, .dt-card, .lh-card'
        );
        const io = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (!entry.isIntersecting) return;
                entry.target.classList.add('lux-in');
                io.unobserve(entry.target);
            });
        }, { threshold: 0.12, rootMargin: '0px 0px -30px 0px' });

        targets.forEach((el, idx) => {
            el.classList.add('lux-reveal');
            el.style.transitionDelay = ((idx % 4) * 70) + 'ms';
            io.observe(el);
        });
    }

    // 3. Hiệu ứng bụi tiên Disney (Pixie Dust) theo chuyển động chuột
    if (!window.matchMedia('(prefers-reduced-motion: reduce)').matches && window.matchMedia('(hover: hover)').matches) {
        let lastSpark = 0;
        const glyphs = ['✦', '✧', '⋆'];
        document.addEventListener('mousemove', e => {
            const now = performance.now();
            if (now - lastSpark < 75) return;
            lastSpark = now;
            const s = document.createElement('span');
            s.className = 'lux-pixie';
            s.textContent = glyphs[Math.floor(Math.random() * glyphs.length)];
            s.style.left = (e.clientX + (Math.random() * 14 - 7)) + 'px';
            s.style.top = (e.clientY + (Math.random() * 14 - 7)) + 'px';
            s.style.fontSize = (10 + Math.random() * 8) + 'px';
            document.body.appendChild(s);
            setTimeout(() => s.remove(), 950);
        }, { passive: true });
    }
})();

// 4. Pháo sao vàng chúc mừng khi đặt đơn / đặt lịch thành công
(() => {
    const okFlash = document.querySelector('.flash:not(.error), .diem-ok');
    if (!okFlash || window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    for (let i = 0; i < 24; i++) {
        const star = document.createElement('span');
        star.className = 'lux-confetti-star';
        star.textContent = i % 2 === 0 ? '✦' : '★';
        star.style.left = (15 + Math.random() * 70) + 'vw';
        star.style.top = (10 + Math.random() * 25) + 'vh';
        star.style.setProperty('--dx', ((Math.random() - 0.5) * 180) + 'px');
        star.style.setProperty('--dy', (80 + Math.random() * 180) + 'px');
        star.style.animationDelay = (Math.random() * 0.35) + 's';
        document.body.appendChild(star);
        setTimeout(() => star.remove(), 1800);
    }
})();

// 5. Nhạc nền hộp nhạc cổ tích (Web Audio API, mặc định tắt)
(() => {
    const btn = document.querySelector('[data-music-toggle]');
    if (!btn) return;
    let ctx = null, timer = null, playing = false, step = 0;
    const notes = [523.25, 659.25, 783.99, 1046.5, 783.99, 659.25, 587.33, 698.46, 880.0, 1046.5, 880.0, 698.46];

    const playNote = (freq) => {
        if (!ctx) return;
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = 'sine';
        osc.frequency.value = freq;
        gain.gain.setValueAtTime(0.001, ctx.currentTime);
        gain.gain.exponentialRampToValueAtTime(0.045, ctx.currentTime + 0.04);
        gain.gain.exponentialRampToValueAtTime(0.0001, ctx.currentTime + 0.9);
        osc.connect(gain);
        gain.connect(ctx.destination);
        osc.start();
        osc.stop(ctx.currentTime + 0.95);
    };

    btn.addEventListener('click', () => {
        playing = !playing;
        btn.setAttribute('aria-pressed', playing ? 'true' : 'false');
        btn.classList.toggle('is-playing', playing);
        btn.querySelector('span').textContent = playing ? '♫ Đang phát' : '♫ Nhạc cổ tích';
        if (playing) {
            ctx = ctx || new (window.AudioContext || window.webkitAudioContext)();
            if (ctx.state === 'suspended') ctx.resume();
            playNote(notes[step++ % notes.length]);
            timer = setInterval(() => playNote(notes[step++ % notes.length]), 520);
        } else {
            clearInterval(timer);
            timer = null;
        }
    });
})();

// 6. Thanh tiến độ cuộn ánh vàng (Scroll Progress Bar) & Tự ẩn Toast thông báo
(() => {
    const bar = document.createElement('div');
    bar.id = 'lux-scroll-bar';
    document.body.appendChild(bar);
    const updateBar = () => {
        const doc = document.documentElement;
        const max = doc.scrollHeight - doc.clientHeight;
        bar.style.width = (max > 0 ? (window.scrollY / max) * 100 : 0) + '%';
    };
    window.addEventListener('scroll', updateBar, { passive: true });
    updateBar();

    document.querySelectorAll('.flash').forEach(el => {
        setTimeout(() => {
            el.style.transition = 'opacity 0.4s ease, transform 0.4s ease';
            el.style.opacity = '0';
            el.style.transform = 'translateY(-10px)';
            setTimeout(() => el.remove(), 420);
        }, 4500);
    });
})();

// 7. Chuông thông báo Header, Giờ mở cửa Live (VN) & Mở màn cổ tích (1 lần/phiên)
(() => {
    const hoursEl = document.querySelector('[data-live-hours]');
    if (hoursEl) {
        const now = new Date();
        const utc = now.getTime() + now.getTimezoneOffset() * 60000;
        const vnHour = new Date(utc + 7 * 3600000).getHours();
        const open = vnHour >= 8 && vnHour < 20;
        hoursEl.innerHTML = `<span class="lux-live-dot ${open ? 'is-open' : ''}"></span> ${open ? 'Đang mở cửa (08:00 – 20:00)' : 'Ngoài giờ (Mở lại 08:00)'}`;
    }

    const bellWrap = document.querySelector('[data-bell-wrap]');
    if (bellWrap) {
        const READ_KEY = 'dragneel:bell_read_ids';
        const countEl = bellWrap.querySelector('[data-bell-count]');
        const listEl = bellWrap.querySelector('[data-bell-list]');
        const getReadSet = () => {
            try { return new Set(JSON.parse(localStorage.getItem(READ_KEY) || '[]').map(Number)); }
            catch { return new Set(); }
        };
        const saveReadSet = (set) => {
            try { localStorage.setItem(READ_KEY, JSON.stringify([...set].slice(-100))); } catch {}
        };
        let allItems = [];

        const renderBell = () => {
            if (!allItems.length) {
                listEl.innerHTML = '<span style="padding:12px;display:block;font-size:12px;opacity:.75;">Chưa có thông báo nào.</span>';
                countEl.hidden = true;
                return;
            }
            const readSet = getReadSet();
            const unreadCount = allItems.filter(i => !readSet.has(Number(i.id))).length;
            countEl.textContent = unreadCount;
            countEl.hidden = unreadCount === 0;
            const headHtml = unreadCount > 0
                ? `<div class="lux-bell-head"><span>Thông báo (${unreadCount} chưa đọc)</span><button type="button" class="lux-bell-markall" data-bell-mark-all>✓ Đánh dấu tất cả</button></div>`
                : `<div class="lux-bell-head"><span>Tất cả đã đọc</span></div>`;
            listEl.innerHTML = headHtml + allItems.map(i => {
                const isRead = readSet.has(Number(i.id));
                return `
                    <a class="lux-bell-item ${isRead ? 'is-read' : 'is-unread'}" data-bell-id="${i.id}" href="${i.maDon ? '/DonThue/Details/' + i.maDon : '/LichHen'}">
                        <div>
                            <b style="display:block;font-size:12px;">${isRead ? '' : '<span class="lux-bell-dot"></span>'}${i.tieuDe}</b>
                            <small>${i.ngay}</small>
                        </div>
                    </a>`;
            }).join('');
        };

        fetch('/TaiKhoan/ThongBaoJson')
            .then(r => r.ok ? r.json() : [])
            .then(items => { allItems = items || []; renderBell(); })
            .catch(() => {});

        listEl.addEventListener('click', e => {
            if (e.target.closest('[data-bell-mark-all]')) {
                e.preventDefault();
                e.stopPropagation();
                const readSet = getReadSet();
                allItems.forEach(i => readSet.add(Number(i.id)));
                saveReadSet(readSet);
                renderBell();
                return;
            }
            const item = e.target.closest('[data-bell-id]');
            if (!item) return;
            const id = Number(item.dataset.bellId);
            const readSet = getReadSet();
            if (!readSet.has(id)) {
                readSet.add(id);
                saveReadSet(readSet);
                renderBell();
            }
        });
    }

    const showRoyalPalace = () => {
        if (document.querySelector('.lux-royal-intro')) return;
        const intro = document.createElement('div');
        intro.className = 'lux-royal-intro';
        intro.setAttribute('aria-hidden', 'true');
        intro.innerHTML = `
            <div class="lux-royal-frame"></div>
            <div class="lux-royal-aura"></div>
            <div class="lux-royal-stars">
                <span>✦</span><span>✧</span><span>✦</span><span>✧</span><span>✦</span><span>✧</span><span>✦</span><span>✧</span>
            </div>
            <div class="lux-royal-stage">
                <div class="lux-royal-crown" aria-hidden="true">
                    <svg viewBox="0 0 64 38" width="46" height="28" fill="none">
                        <path d="M6 30 L12 10 L24 20 L32 4 L40 20 L52 10 L58 30 Z" fill="url(#palaceGold)" stroke="#fff4cf" stroke-width="1.2"/>
                        <rect x="8" y="31" width="48" height="4" rx="2" fill="url(#palaceGold)"/>
                        <circle cx="32" cy="4" r="2.4" fill="#fff6d6"/><circle cx="12" cy="10" r="2" fill="#fff6d6"/><circle cx="52" cy="10" r="2" fill="#fff6d6"/>
                    </svg>
                </div>
                <svg class="lux-palace-svg" viewBox="0 0 420 245" fill="none" xmlns="http://www.w3.org/2000/svg">
                    <defs>
                        <linearGradient id="palaceGold" x1="210" y1="8" x2="210" y2="230" gradientUnits="userSpaceOnUse">
                            <stop offset="0%" stop-color="#fff5d6"/>
                            <stop offset="45%" stop-color="#e7c17a"/>
                            <stop offset="100%" stop-color="#8f6632"/>
                        </linearGradient>
                        <linearGradient id="palaceDome" x1="210" y1="20" x2="210" y2="110" gradientUnits="userSpaceOnUse">
                            <stop offset="0%" stop-color="#fff9e6"/>
                            <stop offset="60%" stop-color="#dfb56c"/>
                            <stop offset="100%" stop-color="#9b7038"/>
                        </linearGradient>
                        <linearGradient id="magicArc" x1="30" y1="158" x2="390" y2="66" gradientUnits="userSpaceOnUse">
                            <stop offset="0%" stop-color="#f3d69b" stop-opacity="0"/>
                            <stop offset="50%" stop-color="#fff6d9" stop-opacity="0.98"/>
                            <stop offset="100%" stop-color="#f3d69b" stop-opacity="0"/>
                        </linearGradient>
                    </defs>
                    <path class="lux-palace-arc" d="M28 164 C 110 24, 310 20, 392 122" stroke="url(#magicArc)" stroke-width="2.4" stroke-linecap="round"/>
                    <circle class="lux-palace-spark" cx="392" cy="122" r="4" fill="#fff6d9"/>
                    <path d="M210 10 L218 36 L202 36 Z" fill="url(#palaceDome)"/>
                    <path d="M210 2 L210 12 M210 4 L221 7 L210 10" stroke="#fff2c6" stroke-width="1.5" stroke-linecap="round"/>
                    <path d="M188 72 C188 44, 232 44, 232 72 Z" fill="url(#palaceDome)"/>
                    <rect x="193" y="72" width="34" height="44" fill="url(#palaceGold)" opacity="0.95"/>
                    <path d="M144 38 L153 70 L135 70 Z" fill="url(#palaceDome)"/>
                    <path d="M144 30 L144 39" stroke="#fff2c6" stroke-width="1.3"/>
                    <rect x="134" y="70" width="20" height="72" fill="url(#palaceGold)" opacity="0.9"/>
                    <path d="M276 38 L285 70 L267 70 Z" fill="url(#palaceDome)"/>
                    <path d="M276 30 L276 39" stroke="#fff2c6" stroke-width="1.3"/>
                    <rect x="266" y="70" width="20" height="72" fill="url(#palaceGold)" opacity="0.9"/>
                    <path d="M90 74 L98 104 L82 104 Z" fill="url(#palaceGold)" opacity="0.92"/>
                    <rect x="81" y="104" width="18" height="94" fill="url(#palaceGold)" opacity="0.84"/>
                    <path d="M330 74 L338 104 L322 104 Z" fill="url(#palaceGold)" opacity="0.92"/>
                    <rect x="321" y="104" width="18" height="94" fill="url(#palaceGold)" opacity="0.84"/>
                    <path d="M99 132 L134 132 L134 106 L193 106 L193 96 L227 96 L227 106 L286 106 L286 132 L321 132 L321 198 L99 198 Z" fill="url(#palaceGold)" opacity="0.88"/>
                    <g fill="#2b1e15" opacity="0.65">
                        <rect x="110" y="148" width="6" height="46" rx="2"/><rect x="124" y="148" width="6" height="46" rx="2"/>
                        <rect x="290" y="148" width="6" height="46" rx="2"/><rect x="304" y="148" width="6" height="46" rx="2"/>
                        <rect x="152" y="140" width="7" height="54" rx="2"/><rect x="168" y="140" width="7" height="54" rx="2"/>
                        <rect x="245" y="140" width="7" height="54" rx="2"/><rect x="261" y="140" width="7" height="54" rx="2"/>
                    </g>
                    <path d="M190 198 V154 C190 138 230 138 230 154 V198 Z" fill="#1a120c"/>
                    <path d="M193 198 V156 C193 143 227 143 227 156 V198" stroke="#fff0c2" stroke-width="1.5" opacity="0.85"/>
                    <rect x="206" y="78" width="8" height="16" rx="4" fill="#fff7da"/>
                    <rect x="141" y="84" width="6" height="14" rx="3" fill="#fff7da"/>
                    <rect x="273" y="84" width="6" height="14" rx="3" fill="#fff7da"/>
                    <rect x="160" y="114" width="6" height="14" rx="3" fill="#fff7da" opacity="0.88"/>
                    <rect x="254" y="114" width="6" height="14" rx="3" fill="#fff7da" opacity="0.88"/>
                    <rect x="64" y="198" width="292" height="5" rx="2.5" fill="url(#palaceGold)"/>
                    <rect x="44" y="206" width="332" height="4" rx="2" fill="url(#palaceGold)" opacity="0.72"/>
                    <ellipse cx="210" cy="222" rx="140" ry="6" fill="url(#palaceGold)" opacity="0.22"/>
                </svg>
                <div class="lux-royal-eyebrow">✦ IMPERIAL BRIDAL ATELIER · EST. 2026 ✦</div>
                <div class="lux-royal-brand">Dragneel</div>
                <div class="lux-royal-sub">Nơi giấc mơ hoàng gia bắt đầu</div>
                <div class="lux-royal-cta">✦ Chạm vào Hoàng cung để mở cửa ✦</div>
            </div>`;
        document.body.appendChild(intro);
        const closeIntro = () => {
            if (intro.classList.contains('is-reveal')) return;
            intro.classList.add('is-reveal');
            setTimeout(() => intro.remove(), 950);
        };
        intro.addEventListener('click', closeIntro);
    };

    if (document.body.dataset.page === 'home' && !sessionStorage.getItem('dragneel:royal_intro') && !window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
        sessionStorage.setItem('dragneel:royal_intro', '1');
        showRoyalPalace();
    }

    document.querySelectorAll('[data-replay-palace]').forEach(btn => {
        btn.addEventListener('click', () => showRoyalPalace());
    });
})();

// 8. Đèn sân khấu (Spotlight), Sao băng Dark Mode, Sao Parallax & Chuyển trang mượt
(() => {
    document.body.classList.remove('lux-magic-off');

    // Spotlight dịu nhẹ ở Hero
    const hero = document.querySelector('.lux-disney-hero');
    if (hero && window.matchMedia('(hover: hover)').matches) {
        hero.addEventListener('mousemove', e => {
            const rect = hero.getBoundingClientRect();
            hero.style.setProperty('--mx', (e.clientX - rect.left) + 'px');
            hero.style.setProperty('--my', (e.clientY - rect.top) + 'px');
        }, { passive: true });
    }

    // Sao Parallax 2 bên lề
    if (!window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
        const pStars = [];
        for (let i = 0; i < 6; i++) {
            const st = document.createElement('span');
            st.className = 'lux-parallax-star';
            st.textContent = i % 2 === 0 ? '✦' : '✧';
            st.style.left = (i % 2 === 0 ? (2 + Math.random() * 4) : (94 + Math.random() * 4)) + 'vw';
            st.style.top = (15 + i * 14) + 'vh';
            st.dataset.speed = (0.04 + (i % 3) * 0.03).toFixed(2);
            document.body.appendChild(st);
            pStars.push(st);
        }
        window.addEventListener('scroll', () => {
            const y = window.scrollY;
            pStars.forEach(s => { s.style.transform = `translateY(${-(y * Number(s.dataset.speed))}px)`; });
        }, { passive: true });
    }

    // Sao băng nhẹ ở Chế độ Vũ Hội Đêm (Dark Mode)
    setInterval(() => {
        if (document.body.classList.contains('lux-magic-off')) return;
        if (document.documentElement.getAttribute('data-theme') !== 'dark') return;
        const star = document.createElement('span');
        star.className = 'lux-shooting-star';
        star.style.left = (20 + Math.random() * 60) + 'vw';
        star.style.top = (5 + Math.random() * 25) + 'vh';
        document.body.appendChild(star);
        setTimeout(() => star.remove(), 1400);
    }, 6500);

    // Chuyển trang tan mờ êm ái
    document.addEventListener('click', e => {
        const a = e.target.closest('a[href]');
        if (!a || a.target === '_blank' || a.hasAttribute('download') || a.getAttribute('href')?.startsWith('#')) return;
        if (a.matches('[href*="/LichHen/Create"], [data-quick-view]')) return;
        if (a.origin !== window.location.origin) return;
        document.body.classList.add('lux-page-leaving');
    });

    // Thanh tiến trình vàng Hoàng gia ở đỉnh trang
    const prog = document.createElement('div');
    prog.className = 'lux-scroll-progress';
    document.body.appendChild(prog);
    const updateProg = () => {
        const h = document.documentElement.scrollHeight - window.innerHeight;
        prog.style.width = (h > 0 ? Math.min(100, (window.scrollY / h) * 100) : 0) + '%';
    };
    window.addEventListener('scroll', updateProg, { passive: true });
    updateProg();

    // Tự động nâng nút nổi lên trên thanh quảng cáo đáy màn hình khi chạy trên Somee.com
    if (window.location.hostname.toLowerCase().includes('somee.com')) {
        document.body.classList.add('on-somee');
    }

    // Lời chào Hoàng gia theo khung giờ Việt Nam
    const greetEl = document.querySelector('[data-royal-greeting]');
    if (greetEl) {
        const h = new Date().getHours();
        greetEl.textContent = h < 12
            ? '✦ Buổi sáng hoàng gia tại Dragneel'
            : h < 18
                ? '✦ Buổi chiều lộng lẫy tại Atelier'
                : '✦ Đêm vũ hội cổ tích tại Dragneel';
    }

    // Con trỏ bụi tiên ánh vàng (Golden Pixie Dust)
    if (window.matchMedia('(hover: hover)').matches && !window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
        let lastDust = 0;
        document.addEventListener('mousemove', e => {
            const now = Date.now();
            if (now - lastDust < 55) return;
            lastDust = now;
            const d = document.createElement('span');
            d.className = 'lux-pixie-dot';
            d.style.left = e.clientX + 'px';
            d.style.top = e.clientY + 'px';
            document.body.appendChild(d);
            setTimeout(() => d.remove(), 750);
        }, { passive: true });
    }
})();
