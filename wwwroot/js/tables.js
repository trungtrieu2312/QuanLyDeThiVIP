// ================== NHÃN HIỂN THỊ ==================
const Labels = {
    // Hành động trong lịch sử xử lý đề (bảng exam_history)
    HISTORY_ACTION: {
        Create: { text: 'Tạo đề', cls: 'gray', icon: 'plus-circle' },
        Update: { text: 'Sửa đề', cls: 'blue', icon: 'pencil' },
        Submit: { text: 'Gửi duyệt', cls: 'amber', icon: 'send' },
        Approve: { text: 'Duyệt', cls: 'green', icon: 'check-circle' },
        Reject: { text: 'Yêu cầu chỉnh sửa', cls: 'red', icon: 'arrow-return-left' },
        Validate: { text: 'Kiểm tra hợp lệ', cls: 'blue', icon: 'shield-check' },
        ReadyToPrint: { text: 'Xác nhận in', cls: 'blue', icon: 'printer' },
        Print: { text: 'In / xuất PDF', cls: 'purple', icon: 'file-earmark-pdf' }
    },

    // Hành động trong nhật ký hoạt động (bảng activity_logs)
    LOG_ACTION: {
        Login: { text: 'Đăng nhập', cls: 'green', icon: 'box-arrow-in-right' },
        LoginFailed: { text: 'Đăng nhập thất bại', cls: 'red', icon: 'x-octagon' },
        LoginBlocked: { text: 'Đăng nhập bị chặn', cls: 'amber', icon: 'lock' },
        ChangePassword: { text: 'Đổi mật khẩu', cls: 'blue', icon: 'key' },
        CreateUser: { text: 'Tạo tài khoản', cls: 'green', icon: 'person-plus' },
        UpdateUser: { text: 'Sửa tài khoản', cls: 'blue', icon: 'pencil-square' },
        LockUser: { text: 'Khóa tài khoản', cls: 'red', icon: 'lock-fill' },
        UnlockUser: { text: 'Mở khóa tài khoản', cls: 'green', icon: 'unlock' },
        ResetPassword: { text: 'Đặt lại mật khẩu', cls: 'amber', icon: 'key-fill' },
        PrintExam: { text: 'In đề', cls: 'purple', icon: 'printer' },
        ExportPdf: { text: 'Xuất PDF', cls: 'purple', icon: 'file-earmark-pdf' }
    },

    EXAM_TYPE: { MultipleChoice: 'Trắc nghiệm', Essay: 'Tự luận', Mixed: 'Kết hợp' },
    QUESTION_TYPE: { MultipleChoice: 'Trắc nghiệm', Essay: 'Tự luận' },
    DIFFICULTY: { Easy: 'Dễ', Medium: 'Trung bình', Hard: 'Khó' },

    // Tạo nhãn có màu và icon; gặp hành động lạ thì hiện nguyên tên
    badge(map, key) {
        const m = map[key] || { text: key, cls: 'gray', icon: 'dot' };
        return `<span class="badge badge-${m.cls}"><i class="bi bi-${m.icon}"></i>${UI.esc(m.text)}</span>`;
    },

    text(map, key) {
        return (map[key] && map[key].text) || key;
    }
};

// ================== THANH PHÂN TRANG ==================
// el: phần tử <div class="pagination">; state: { page, pageSize, total }; onChange(trangMới)
const Pager = {
    render(el, { page, pageSize, total }, onChange) {
        if (!total) { el.innerHTML = ''; return; }

        const pages = Math.max(1, Math.ceil(total / pageSize));
        const from = (page - 1) * pageSize + 1;
        const to = Math.min(total, page * pageSize);

        // Chỉ hiện trang đầu, trang cuối và các trang sát trang hiện tại
        const nums = [...new Set([1, pages, page - 1, page, page + 1])]
            .filter(n => n >= 1 && n <= pages)
            .sort((a, b) => a - b);

        let buttons = '';
        let prev = 0;
        for (const n of nums) {
            if (prev && n - prev > 1) buttons += '<span class="text-muted">…</span>';
            buttons += `<button class="btn btn-sm ${n === page ? '' : 'btn-secondary'}" data-p="${n}">${n}</button>`;
            prev = n;
        }

        el.innerHTML = `
      <div>Hiển thị ${from}–${to} / ${total}</div>
      <div class="pages">
        <button class="btn btn-secondary btn-sm" data-p="${page - 1}" ${page <= 1 ? 'disabled' : ''} aria-label="Trang trước"><i class="bi bi-chevron-left"></i></button>
        ${buttons}
        <button class="btn btn-secondary btn-sm" data-p="${page + 1}" ${page >= pages ? 'disabled' : ''} aria-label="Trang sau"><i class="bi bi-chevron-right"></i></button>
      </div>`;

        el.onclick = (e) => {
            const btn = e.target.closest('button[data-p]');
            if (!btn || btn.disabled) return;
            const p = Number(btn.dataset.p);
            if (p >= 1 && p <= pages && p !== page) onChange(p);
        };
    }
};