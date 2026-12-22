const UI = {
    openModal(id) { document.getElementById(id).classList.remove('hidden'); },
    closeModal(id) { document.getElementById(id).classList.add('hidden'); },

    // QUAN TRỌNG: luôn dùng hàm này khi chèn dữ liệu từ API vào innerHTML,
    // nếu không, nội dung có chứa thẻ HTML/script sẽ chạy trên trình duyệt người xem
    esc(value) {
        return String(value ?? '').replace(/[&<>"']/g, c => (
            { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]
        ));
    },

    // ---------- Ngày giờ ----------
    pad(n) { return String(n).padStart(2, '0'); },

    toDate(s) {
        if (!s) return null;
        const d = new Date(s);
        return isNaN(d) ? null : d;
    },

    fmtDate(s) {
        const d = UI.toDate(s);
        return d ? `${UI.pad(d.getDate())}/${UI.pad(d.getMonth() + 1)}/${d.getFullYear()}` : '—';
    },

    fmtDateTime(s) {
        const d = UI.toDate(s);
        return d ? `${UI.fmtDate(s)} ${UI.pad(d.getHours())}:${UI.pad(d.getMinutes())}` : '—';
    },

    // ---------- Nhãn trạng thái đề thi ----------
    STATUS: {
        Draft: { text: 'Nháp', cls: 'gray', icon: 'pencil' },
        Pending: { text: 'Chờ duyệt', cls: 'amber', icon: 'hourglass-split' },
        NeedsRevision: { text: 'Cần chỉnh sửa', cls: 'red', icon: 'arrow-return-left' },
        Approved: { text: 'Đã duyệt', cls: 'green', icon: 'check-circle' },
        ReadyToPrint: { text: 'Sẵn sàng in', cls: 'blue', icon: 'printer' },
        Printed: { text: 'Đã in', cls: 'purple', icon: 'check2-all' }
    },

    statusBadge(status) {
        const s = UI.STATUS[status] || { text: status, cls: 'gray', icon: 'question-circle' };
        return `<span class="badge badge-${s.cls}"><i class="bi bi-${s.icon}"></i>${UI.esc(s.text)}</span>`;
    },

    // ---------- Thông báo nổi ----------
    toast(message, type = 'info') {
        let box = document.getElementById('toast-box');
        if (!box) {
            box = document.createElement('div');
            box.id = 'toast-box';
            document.body.appendChild(box);
        }
        const icons = { success: 'check-circle-fill', error: 'x-circle-fill', info: 'info-circle-fill' };
        const el = document.createElement('div');
        el.className = `toast toast-${type}`;
        el.innerHTML = `<i class="bi bi-${icons[type] || icons.info}"></i><div>${UI.esc(message)}</div>`;
        box.appendChild(el);
        setTimeout(() => el.remove(), type === 'error' ? 6000 : 3500);
    },
    success(message) { UI.toast(message, 'success'); },
    error(message) { UI.toast(message, 'error'); },

    // ---------- Hộp thoại xác nhận: const ok = await UI.confirm({...}) ----------
    confirm({ title = 'Xác nhận', message = '', confirmText = 'Đồng ý', cancelText = 'Hủy', danger = false } = {}) {
        return new Promise(resolve => {
            const wrap = document.createElement('div');
            wrap.className = 'modal-backdrop';
            wrap.innerHTML = `
        <div class="modal" role="dialog" aria-modal="true">
          <div class="modal-head">
            <i class="bi bi-${danger ? 'exclamation-triangle-fill' : 'question-circle-fill'}"
               style="color: var(--${danger ? 'danger' : 'primary'})"></i>
            ${UI.esc(title)}
          </div>
          <div class="modal-body">${UI.esc(message)}</div>
          <div class="modal-foot">
            <button class="btn btn-secondary" data-r="0">${UI.esc(cancelText)}</button>
            <button class="btn ${danger ? 'btn-danger' : ''}" data-r="1">${UI.esc(confirmText)}</button>
          </div>
        </div>`;

            const onKey = (e) => { if (e.key === 'Escape') close(false); };
            const close = (result) => {
                document.removeEventListener('keydown', onKey);
                wrap.remove();
                resolve(result);
            };

            wrap.addEventListener('click', (e) => {
                if (e.target === wrap) return close(false);          // bấm ra ngoài = hủy
                const btn = e.target.closest('[data-r]');
                if (btn) close(btn.dataset.r === '1');
            });
            document.addEventListener('keydown', onKey);
            document.body.appendChild(wrap);
            wrap.querySelector('[data-r="1"]').focus();
        });
    },

    // ---------- Nút đang xử lý ----------
    setLoading(btn, loading, text = 'Đang xử lý...') {
        if (loading) {
            btn.dataset.html = btn.innerHTML;
            btn.disabled = true;
            btn.innerHTML = `<span class="spinner"></span> ${UI.esc(text)}`;
        } else {
            btn.disabled = false;
            if (btn.dataset.html !== undefined) btn.innerHTML = btn.dataset.html;
        }
    },

    debounce(fn, ms = 300) {
        let timer;
        return (...args) => {
            clearTimeout(timer);
            timer = setTimeout(() => fn(...args), ms);
        };
    }
};

// Nút con mắt hiện/ẩn mật khẩu (dùng chung cho mọi trang): <button type="button" class="btn-icon pw-toggle">
document.addEventListener('click', (e) => {
    const btn = e.target.closest('.pw-toggle');
    if (!btn) return;
    const input = btn.closest('.input-icon').querySelector('input');
    const show = input.type === 'password';
    input.type = show ? 'text' : 'password';
    btn.innerHTML = `<i class="bi bi-eye${show ? '-slash' : ''}"></i>`;
});

// Các nút Hủy và Đóng khai báo id hộp thoại trong data-close.
document.addEventListener('click', event => {
    const button = event.target.closest('[data-close]');
    if (button) UI.closeModal(button.dataset.close);
});
