(() => {
    'use strict';
    const root = document.querySelector('[data-chatbot]');
    if (!root) return;

    const panel = root.querySelector('[data-cb-panel]');
    const msgs = root.querySelector('[data-cb-messages]');
    const form = root.querySelector('[data-cb-form]');
    const input = root.querySelector('[data-cb-input]');
    const history = [];

    root.querySelectorAll('[data-cb-toggle]').forEach(btn => {
        btn.addEventListener('click', () => {
            panel.hidden = !panel.hidden;
            if (!panel.hidden) input.focus();
        });
    });

    const formatReply = (text) => {
        const esc = String(text || '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;');
        return esc
            .replace(/\*\*(.+?)\*\*/g, '<b>$1</b>')
            .replace(/\*(.+?)\*/g, '<em>$1</em>')
            .replace(/\n/g, '<br>');
    };

    const appendMsg = (text, who) => {
        const div = document.createElement('div');
        div.className = 'cb-msg ' + who;
        if (who === 'bot') div.innerHTML = formatReply(text);
        else div.textContent = text;
        msgs.appendChild(div);
        msgs.scrollTop = msgs.scrollHeight;
        return div;
    };

    const sendQuestion = async (q) => {
        const text = (q || '').trim();
        if (!text) return;
        appendMsg(text, 'user');
        input.value = '';
        const typing = appendMsg('Đang suy nghĩ...', 'bot');
        try {
            const res = await fetch('/ChatBot/Hoi', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ cauHoi: text, lichSu: history.slice(-6) })
            });
            const data = await res.json();
            const reply = data.traLoi || 'Mình chưa rõ câu hỏi, bạn nói rõ hơn giúp mình nhé!';
            typing.innerHTML = formatReply(reply);
            history.push({ role: 'user', text });
            history.push({ role: 'bot', text: reply });
        } catch {
            typing.textContent = 'Không kết nối được trợ lý AI lúc này, bạn thử lại sau nhé!';
        }
        msgs.scrollTop = msgs.scrollHeight;
    };

    form.addEventListener('submit', e => {
        e.preventDefault();
        sendQuestion(input.value);
    });

    root.querySelectorAll('[data-cb-quick]').forEach(chip => {
        chip.addEventListener('click', () => sendQuestion(chip.dataset.cbQuick));
    });
})();
