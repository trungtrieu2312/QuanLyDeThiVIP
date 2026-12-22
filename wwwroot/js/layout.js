const ROLE_LABEL = {
    Admin: 'Quản trị viên',
    GiaoVien: 'Giáo viên',
    TruongBoMon: 'Trưởng bộ môn',
    KhaoThi: 'Khảo thí'
};

const HOME_URL = '/home.html';

// ready: false => mục hiện mờ kèm chữ "Sắp có". Làm xong trang nào thì đổi thành true.
const MENU = {
    Admin: [
        { href: '/admin/dashboard.html', icon: 'speedometer2', text: 'Tổng quan', desc: 'Thống kê đề thi, người dùng, lượt in', ready: true },
        { href: '/admin/users.html', icon: 'people', text: 'Người dùng', desc: 'Thêm, sửa, khóa tài khoản, đặt lại mật khẩu', ready: true },
        { href: '/admin/departments.html', icon: 'diagram-3', text: 'Bộ môn', desc: 'Quản lý bộ môn và gán Trưởng bộ môn', ready: true },
        { href: '/admin/subjects.html', icon: 'book', text: 'Môn học', desc: 'Quản lý môn học theo bộ môn', ready: true },
        { href: '/admin/exam-periods.html', icon: 'calendar-event', text: 'Đợt thi', desc: 'Tạo, sửa, đóng đợt thi', ready: true },
        { href: '/admin/exams.html', icon: 'files', text: 'Tất cả đề thi', desc: 'Xem mọi đề ở mọi trạng thái', ready: true },
        { href: '/admin/history.html', icon: 'clock-history', text: 'Lịch sử xử lý', desc: 'Theo dõi duyệt, trả về, in trên toàn hệ thống', ready: true },
        { href: '/admin/logs.html', icon: 'journal-text', text: 'Nhật ký hoạt động', desc: 'Đăng nhập và các thao tác quản trị', ready: true }
    ],
    GiaoVien: [
        { href: '/giaovien/exams.html', icon: 'file-earmark-text', text: 'Đề thi của tôi', desc: 'Tra cứu, xem trạng thái, gửi duyệt', ready: true },
        { href: '/giaovien/exam-edit.html', icon: 'pencil-square', text: 'Soạn đề mới', desc: 'Tạo đề và soạn câu hỏi', ready: true }
    ],
    TruongBoMon: [
        { href: '/truongbomon/reviews.html', icon: 'clipboard-check', text: 'Duyệt đề thi', desc: 'Xem, đánh giá, duyệt hoặc yêu cầu sửa', ready: true },
        { href: '/truongbomon/history.html', icon: 'clock-history', text: 'Lịch sử xử lý', desc: 'Các đề bộ môn đã duyệt hoặc trả về', ready: true }
    ],
    KhaoThi: [
        { href: '/khaothi/printing.html', icon: 'printer', text: 'Kiểm tra và in đề', desc: 'Tra cứu, kiểm tra hợp lệ, in và xuất PDF', ready: true }
    ]
};

const Layout = {
    menuFor(role) { return MENU[role] || []; },

    // Gọi ở đầu mỗi trang (sau khi đã nạp api.js, ui.js, layout.js).
    //   title : tiêu đề hiện ở thanh trên
    //   roles : danh sách vai trò được vào trang này (bỏ trống = ai đăng nhập cũng vào được)
    //   active: đường dẫn mục menu cần tô sáng (bỏ trống = trang hiện tại)
    // Trả về thông tin người dùng, hoặc null nếu đang chuyển trang đi nơi khác.
    init({ title = '', roles = null, active = null } = {}) {
        const user = Auth.requireLogin();
        if (!user) return null;

        const path = location.pathname.toLowerCase();

        // Bị Admin đặt lại mật khẩu: phải đổi mật khẩu trước khi làm gì khác
        if (user.mustChangePassword && path !== '/change-password.html') {
            location.href = '/change-password.html';
            return null;
        }
        // Sai vai trò: đưa về trang chủ
        if (roles && !roles.includes(user.role)) {
            location.href = HOME_URL;
            return null;
        }

        const current = (active || path).toLowerCase();
        const items = [
            { href: HOME_URL, icon: 'house-door', text: 'Trang chủ', ready: true },
            ...Layout.menuFor(user.role)
        ];
        const nav = [];
        const shortcuts = [];
        for (const it of items) {
            if (it.href === '/admin/users.html') nav.push('<small>Quản lý</small>');
            if (it.href === '/admin/history.html') nav.push('<small>Theo dõi</small>');
            const icon = `<i class="bi bi-${it.icon}" aria-hidden="true"></i>`;
            if (!it.ready) {
                nav.push(`<span class="nav-link disabled">${icon}<span>${it.text}</span><small class="soon">Sắp có</small></span>`);
                continue;
            }
            const active = current === it.href ? 'aria-current="page"' : '';
            nav.push(`<a class="nav-link" ${active} href="${it.href}" title="${it.text}" aria-label="${it.text}">
                ${icon}<span>${it.text}</span></a>`);
            shortcuts.push(`<a ${active} href="${it.href}">${icon}<span>${it.text}</span></a>`);
        }

        // Chữ cái đầu của họ và tên để làm avatar
        const words = (user.fullName || '').normalize('NFC').trim().split(/\s+/).filter(Boolean);
        const initials = words.length === 0 ? '?'
            : (words.length === 1 ? words[0][0] : words[0][0] + words[words.length - 1][0]).toLocaleUpperCase('vi');
        const roleText = ROLE_LABEL[user.role] || user.role;
        const today = new Date().toLocaleDateString('vi-VN', { weekday: 'long', day: '2-digit', month: '2-digit', year: 'numeric' });
        const year = new Date().getFullYear();

        const shell = document.createElement('div');
        shell.className = 'shell';
        shell.innerHTML = `
      <header class="app-header">
        <a class="brand" href="${HOME_URL}" aria-label="Quản lý đề thi – Trang chủ">
          <span class="brand-mark"><i class="bi bi-mortarboard-fill"></i></span>
          <span class="brand-text"><b>Quản lý đề thi</b><small>Hệ thống khảo thí</small></span>
        </a>
        <div class="hd">
          <button class="btn-icon menu-toggle" id="menu-toggle" type="button" aria-controls="sidebar">
            <i class="bi bi-layout-sidebar-inset" aria-hidden="true"></i>
          </button>
          <div class="hd-title">
            ${path === HOME_URL ? '' : `<a href="${HOME_URL}">Trang chủ</a><i class="bi bi-chevron-right"></i>`}
            <h2>${UI.esc(title)}</h2>
          </div>
          <div class="hd-right">
            <span class="hd-date"><i class="bi bi-calendar3"></i>${UI.esc(today)}</span>
            <button class="quick-open" type="button" aria-label="Tìm chức năng" aria-haspopup="dialog">
              <i class="bi bi-grid-fill"></i><span>Chức năng</span><kbd>/</kbd>
            </button>
            <button type="button" class="btn-icon" id="theme" aria-label="Đổi giao diện"></button>
            <button type="button" class="btn-icon" id="bell" aria-label="Thông báo" title="Thông báo"><i class="bi bi-bell"></i></button>
            <div class="hd-user-wrap">
              <button class="hd-user" id="user-btn" aria-haspopup="menu" aria-expanded="false" aria-controls="user-dropdown">
                <span class="hd-avatar">${UI.esc(initials)}</span>
                <span class="hd-user-text"><b>${UI.esc(user.fullName)}</b><small>${UI.esc(roleText)}</small></span>
                <i class="bi bi-chevron-down hd-caret"></i>
              </button>
              <div class="hd-drop" id="user-dropdown" role="menu">
                <div class="hd-drop-head">
                  <span class="hd-avatar hd-avatar-lg">${UI.esc(initials)}</span>
                  <div class="hd-drop-info">
                    <b>${UI.esc(user.fullName)}</b>
                    <small>${UI.esc(user.email || '')}</small>
                    <span class="hd-role">${UI.esc(roleText)}</span>
                  </div>
                </div>
                <a role="menuitem" href="/change-password.html"><i class="bi bi-key"></i>Đổi mật khẩu</a>
                <button role="menuitem" class="danger" id="logout-btn" type="button"><i class="bi bi-box-arrow-right"></i>Đăng xuất</button>
              </div>
            </div>
          </div>
        </div>
      </header>

      <aside class="sidebar" id="sidebar">
        <nav class="nav" aria-label="Điều hướng chính"><small>Không gian làm việc</small>${nav.join('')}</nav>
      </aside>
      <div class="sidebar-overlay" id="sidebar-overlay"></div>
      <div class="main">
        <div class="content-wrap" id="content-slot"></div>

        <footer class="ft">
          <div class="ft-brand"><i class="bi bi-mortarboard-fill"></i><div>Hệ thống quản lý đề thi<small>© ${year} · Hệ thống khảo thí</small></div></div>
          <nav class="ft-links" aria-label="Chân trang">
            <a href="${HOME_URL}"><i class="bi bi-house-door"></i> Trang chủ</a>
            <a href="/change-password.html"><i class="bi bi-key"></i> Đổi mật khẩu</a>
            <button type="button" class="btn-icon" id="to-top" aria-label="Về đầu trang" title="Về đầu trang"><i class="bi bi-arrow-up"></i></button>
          </nav>
        </footer>
        <dialog class="finder" aria-label="Tìm chức năng">
          <div class="finder-head">
            <h2><i class="bi bi-grid-fill"></i> Chọn chức năng</h2>
            <button type="button" class="btn-icon" aria-label="Đóng"><i class="bi bi-x-lg"></i></button>
          </div>
          <div class="finder-search"><i class="bi bi-search"></i>
            <input type="search" autofocus placeholder="Tìm theo tên chức năng…" aria-label="Tìm chức năng">
          </div>
          <nav aria-label="Chọn chức năng">${shortcuts.join('')}</nav>
          <p hidden role="status">Không tìm thấy chức năng phù hợp.</p>
        </dialog>
      </div>`;

        // Đưa phần nội dung riêng của trang (<main id="content">) vào khung
        const content = document.getElementById('content');
        document.body.prepend(shell);
        shell.querySelector('#content-slot').appendChild(content);

        document.title = (title ? title + ' - ' : '') + 'Quản lý đề thi';
        Layout.bindEvents(shell);
        const theme = shell.querySelector('#theme');
        const paint = () => {
            const dark = localStorage.getItem('theme') === 'dark';
            document.documentElement.classList.toggle('dark', dark);
            theme.innerHTML = dark ? '<i class="bi bi-sun"></i>' : '<i class="bi bi-moon-stars"></i>';
            theme.title = dark ? 'Chế độ sáng' : 'Chế độ tối';
        };
        theme.onclick = () => {
            localStorage.setItem('theme', document.documentElement.classList.contains('dark') ? 'light' : 'dark');
            paint();
        };
        paint();
        if (!user.mustChangePassword) import('./activity.js').then(m => m.initBell(user));
        else shell.querySelector('#bell').hidden = true;
        return user;
    },

    bindEvents(shell) {
        const sidebar = shell.querySelector('#sidebar');
        const overlay = shell.querySelector('#sidebar-overlay');
        const dropdown = shell.querySelector('#user-dropdown');
        const userBtn = shell.querySelector('#user-btn');

        shell.querySelector('#to-top').onclick = () => window.scrollTo(0, 0);
        const finder = shell.querySelector('.finder');
        const input = finder.querySelector('input');
        const links = [...finder.querySelectorAll('a')];
        const normalize = value => value.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd');
        const filter = () => {
            const term = normalize(input.value.trim());
            links.forEach(a => a.hidden = !normalize(a.textContent).includes(term));
            finder.querySelector('p').hidden = links.some(a => !a.hidden);
        };
        finder.querySelector('button').onclick = () => finder.close();
        finder.addEventListener('click', e => {
            if (e.target !== finder) return;
            const box = finder.getBoundingClientRect();
            if (e.clientX < box.left || e.clientX > box.right ||
                e.clientY < box.top || e.clientY > box.bottom) finder.close();
        });
        const showFinder = () => {
            setSidebar(false);
            setDropdown(false);
            input.value = '';
            filter();
            finder.showModal();
        };
        input.addEventListener('input', filter);
        finder.addEventListener('keydown', e => {
            if (e.isComposing) return;
            if (e.key.startsWith('Arrow')) {
                if (e.target === input && !['ArrowDown', 'ArrowUp'].includes(e.key)) return;
                const visible = links.filter(a => !a.hidden);
                if (!visible.length) return;
                const columns = getComputedStyle(finder.querySelector('nav')).gridTemplateColumns.split(' ').length;
                const step = { ArrowRight: 1, ArrowLeft: -1, ArrowDown: columns, ArrowUp: -columns }[e.key];
                const index = visible.indexOf(e.target);
                const next = index < 0 ? (step > 0 ? 0 : visible.length - 1) : index + step;
                e.preventDefault();
                (visible[next] || input).focus();
                return;
            }
            if (e.key === 'Escape') {
                e.preventDefault();
                finder.close();
                return;
            }
            if (e.key === 'Enter' && e.target === input) {
                e.preventDefault();
                links.find(a => !a.hidden)?.click();
            }
        });
        shell.querySelector('.quick-open').onclick = showFinder;
        document.addEventListener('keydown', e => {
            if (e.key !== '/' || e.ctrlKey || e.metaKey || e.altKey || e.target.isContentEditable ||
                e.target.closest('input,textarea,select') || document.querySelector('dialog[open],.modal-backdrop:not(.hidden)')) return;
            e.preventDefault();
            showFinder();
        });

        const toggle = shell.querySelector('#menu-toggle');
        const mobile = matchMedia('(max-width: 900px)');
        const setSidebar = open => {
            const small = mobile.matches;
            const compact = !small && localStorage.getItem('compactNav') === '1';
            shell.classList.toggle('compact', compact);
            sidebar.classList.toggle('open', small && open);
            sidebar.inert = small && !open;
            overlay.classList.toggle('open', small && open);
            const label = small ? (open ? 'Đóng menu' : 'Mở menu') : (compact ? 'Mở rộng menu' : 'Thu gọn menu');
            toggle.title = label;
            toggle.setAttribute('aria-label', label);
            toggle.setAttribute('aria-expanded', String(small ? open : !compact));
            toggle.firstElementChild.className = small ? (open ? 'bi bi-x-lg' : 'bi bi-list') : 'bi bi-layout-sidebar-inset';
        };
        setSidebar(false);
        mobile.addEventListener('change', () => setSidebar(false));
        const setDropdown = (open) => {
            dropdown.classList.toggle('open', open);
            userBtn.setAttribute('aria-expanded', open ? 'true' : 'false');
        };

        toggle.addEventListener('click', () => {
            if (!mobile.matches) localStorage.setItem('compactNav', shell.classList.contains('compact') ? '0' : '1');
            setSidebar(!sidebar.classList.contains('open'));
        });
        overlay.addEventListener('click', () => setSidebar(false));

        userBtn.addEventListener('click', (e) => {
            e.stopPropagation();
            setSidebar(false);
            setDropdown(!dropdown.classList.contains('open'));
        });
        dropdown.addEventListener('click', (e) => e.stopPropagation());
        document.addEventListener('click', () => setDropdown(false));
        document.addEventListener('keydown', (e) => {
            if (e.key === 'Escape') { setDropdown(false); setSidebar(false); }
        });

        shell.querySelector('#logout-btn').addEventListener('click', async () => {
            setDropdown(false);
            const ok = await UI.confirm({
                title: 'Đăng xuất',
                message: 'Bạn có chắc muốn đăng xuất?',
                confirmText: 'Đăng xuất',
                danger: true
            });
            if (ok) Auth.logout();
        });
    }
};