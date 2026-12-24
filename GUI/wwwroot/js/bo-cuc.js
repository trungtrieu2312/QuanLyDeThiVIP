const TEN_VAI_TRO = {
  Admin: 'Quản trị viên',
  GiaoVien: 'Giáo viên',
  TruongBoMon: 'Trưởng bộ môn',
  KhaoThi: 'Khảo thí'
};

const TRANG_CHU = '/trang-chu.html';

// ready: false => mục hiện mờ kèm chữ "Sắp có". Làm xong trang nào thì đổi thành true.
const TRINH_DON = {
  Admin: [
    {
      href: '/admin/tong-quan.html',
      icon: 'speedometer2',
      text: 'Tổng quan',
      desc: 'Thống kê đề thi, người dùng, lượt in',
      ready: true
    },
    {
      href: '/admin/nguoi-dung.html',
      icon: 'people',
      text: 'Người dùng',
      desc: 'Thêm, sửa, khóa tài khoản, đặt lại mật khẩu',
      ready: true
    },
    {
      href: '/admin/khoa.html',
      icon: 'buildings',
      text: 'Khoa',
      desc: 'Quản lý khoa và thống kê bộ môn',
      ready: true
    },
    {
      href: '/admin/bo-mon.html',
      icon: 'diagram-3',
      text: 'Bộ môn',
      desc: 'Quản lý bộ môn và gán Trưởng bộ môn',
      ready: true
    },
    {
      href: '/admin/mon-hoc.html',
      icon: 'book',
      text: 'Môn học',
      desc: 'Quản lý môn học theo bộ môn',
      ready: true
    },
    {
      href: '/admin/dot-thi.html',
      icon: 'calendar-event',
      text: 'Đợt thi',
      desc: 'Tạo, sửa, đóng đợt thi',
      ready: true
    },
    {
      href: '/admin/de-thi.html',
      icon: 'files',
      text: 'Tất cả đề thi',
      desc: 'Xem mọi đề ở mọi trạng thái',
      ready: true
    },
    {
      href: '/admin/lich-su.html',
      icon: 'clock-history',
      text: 'Lịch sử xử lý',
      desc: 'Theo dõi duyệt, trả về, in trên toàn hệ thống',
      ready: true
    },
    {
      href: '/lich-su-in.html',
      icon: 'clock-history',
      text: 'Lịch sử in',
      desc: 'Số bản yêu cầu, người in và lý do in lại',
      ready: true
    },
    {
      href: '/admin/dang-nhap.html',
      icon: 'shield-lock',
      text: 'Lịch sử đăng nhập',
      desc: 'Tra cứu phiên đăng nhập và thiết bị',
      ready: true
    },
    {
      href: '/admin/nhat-ky.html',
      icon: 'journal-text',
      text: 'Nhật ký hoạt động',
      desc: 'Đăng nhập và các thao tác quản trị',
      ready: true
    }
  ],
  GiaoVien: [
    {
      href: '/giaovien/de-thi.html',
      icon: 'file-earmark-text',
      text: 'Đề thi của tôi',
      desc: 'Tra cứu, xem trạng thái, gửi duyệt',
      ready: true
    },
    {
      href: '/giaovien/soan-de.html',
      icon: 'pencil-square',
      text: 'Soạn đề mới',
      desc: 'Tạo đề và soạn câu hỏi',
      ready: true
    }
  ],
  TruongBoMon: [
    {
      href: '/truongbomon/duyet-de.html',
      icon: 'clipboard-check',
      text: 'Duyệt đề thi',
      desc: 'Xem, đánh giá, duyệt hoặc yêu cầu sửa',
      ready: true
    },
    {
      href: '/truongbomon/lich-su.html',
      icon: 'clock-history',
      text: 'Lịch sử xử lý',
      desc: 'Các đề bộ môn đã duyệt hoặc trả về',
      ready: true
    }
  ],
  KhaoThi: [
    {
      href: '/khaothi/in-de.html',
      icon: 'printer',
      text: 'Tra cứu và in đề',
      desc: 'Tra cứu, kiểm tra hợp lệ, in và xuất PDF',
      ready: true
    },
    {
      href: '/lich-su-in.html',
      icon: 'clock-history',
      text: 'Lịch sử in',
      desc: 'Số bản yêu cầu, người in và lý do in lại',
      ready: true
    }
  ]
};

const BoCuc = {
  trinhDonCho(vaiTro) {
    return [...(TRINH_DON[vaiTro] || [])];
  },

  // Gọi ở đầu mỗi trang (sau khi đã nạp api.js, giao-dien.js, bo-cuc.js).
  //   title : tiêu đề hiện ở thanh trên
  //   roles : danh sách vai trò được vào trang này (bỏ trống = ai đăng nhập cũng vào được)
  //   active: đường dẫn mục menu cần tô sáng (bỏ trống = trang hiện tại)
  // Trả về thông tin người dùng, hoặc null nếu đang chuyển trang đi nơi khác.
  khoiTao({ title: tieuDe = '', roles: cacVaiTro = null, active: dangHoatDong = null } = {}) {
    const nguoiDung = XacThuc.yeuCauDangNhap();
    if (!nguoiDung) return null;

    const duongDanTrang = location.pathname.toLowerCase();

    // Bị Admin đặt lại mật khẩu: phải đổi mật khẩu trước khi làm gì khác
    if (nguoiDung.mustChangePassword && duongDanTrang !== '/doi-mat-khau.html') {
      location.href = '/doi-mat-khau.html';
      return null;
    }
    // Sai vai trò: đưa về trang chủ
    if (cacVaiTro && !cacVaiTro.includes(nguoiDung.role)) {
      location.href = TRANG_CHU;
      return null;
    }

    const hienTai = (dangHoatDong || duongDanTrang).toLowerCase();
    const danhSach = [
      { href: TRANG_CHU, icon: 'house-door', text: 'Trang chủ', ready: true },
      ...BoCuc.trinhDonCho(nguoiDung.role)
    ];
    const dieuHuong = [];
    const phimTat = [];
    for (const mucHienTai of danhSach) {
      if (mucHienTai.href === '/admin/nguoi-dung.html') dieuHuong.push('<small>Quản lý</small>');
      if (mucHienTai.href === '/admin/lich-su.html') dieuHuong.push('<small>Theo dõi</small>');
      const bieuTuong = `<i class="bi bi-${mucHienTai.icon}" aria-hidden="true"></i>`;
      if (!mucHienTai.ready) {
        dieuHuong.push(
          `<span class="nav-link disabled">${bieuTuong}<span>${mucHienTai.text}</span><small class="soon">Sắp có</small></span>`
        );
        continue;
      }
      const dangHoatDong = hienTai === mucHienTai.href ? 'aria-current="page"' : '';
      dieuHuong.push(`<a class="nav-link" ${dangHoatDong} href="${mucHienTai.href}" title="${mucHienTai.text}" aria-label="${mucHienTai.text}">
                ${bieuTuong}<span>${mucHienTai.text}</span></a>`);
      phimTat.push(`<a ${dangHoatDong} href="${mucHienTai.href}">${bieuTuong}<span>${mucHienTai.text}</span></a>`);
    }

    // Chữ cái đầu của họ và tên để làm avatar
    const cacTu = (nguoiDung.fullName || '').normalize('NFC').trim().split(/\s+/).filter(Boolean);
    const chuCaiDau =
      cacTu.length === 0
        ? '?'
        : (cacTu.length === 1 ? cacTu[0][0] : cacTu[0][0] + cacTu[cacTu.length - 1][0]).toLocaleUpperCase('vi');
    const tenVaiTro = TEN_VAI_TRO[nguoiDung.role] || nguoiDung.role;
    const homNay = new Date().toLocaleDateString('vi-VN', {
      weekday: 'long',
      day: '2-digit',
      month: '2-digit',
      year: 'numeric'
    });
    const nam = new Date().getFullYear();

    const khungTrang = document.createElement('div');
    khungTrang.className = 'shell';
    khungTrang.innerHTML = `
      <header class="app-header">
        <a class="brand" href="${TRANG_CHU}" aria-label="Quản lý đề thi – Trang chủ">
          <span class="brand-mark"><i class="bi bi-mortarboard-fill"></i></span>
          <span class="brand-text"><b>Quản lý đề thi</b><small>Hệ thống khảo thí</small></span>
        </a>
        <div class="hd">
          <button class="btn-icon menu-toggle" id="menu-toggle" type="button" aria-controls="sidebar">
            <i class="bi bi-layout-sidebar-inset" aria-hidden="true"></i>
          </button>
          <div class="hd-title">
            ${duongDanTrang === TRANG_CHU ? '' : `<a href="${TRANG_CHU}">Trang chủ</a><i class="bi bi-chevron-right"></i>`}
            <h2>${GiaoDien.maHoaHtml(tieuDe)}</h2>
          </div>
          <div class="hd-right">
            <span class="hd-date"><i class="bi bi-calendar3"></i>${GiaoDien.maHoaHtml(homNay)}</span>
            <button class="quick-open" type="button" aria-label="Tìm chức năng" aria-haspopup="dialog">
              <i class="bi bi-grid-fill"></i><span>Chức năng</span><kbd>/</kbd>
            </button>
            <button type="button" class="btn-icon" id="theme" aria-label="Đổi giao diện"></button>
            <div class="hd-user-wrap">
              <button class="hd-user" id="user-btn" aria-haspopup="menu" aria-expanded="false" aria-controls="user-dropdown">
                <span class="hd-avatar">${GiaoDien.maHoaHtml(chuCaiDau)}</span>
                <span class="hd-user-text"><b>${GiaoDien.maHoaHtml(nguoiDung.fullName)}</b><small>${GiaoDien.maHoaHtml(tenVaiTro)}</small></span>
                <i class="bi bi-chevron-down hd-caret"></i>
              </button>
              <div class="hd-drop" id="user-dropdown" role="menu">
                <div class="hd-drop-head">
                  <span class="hd-avatar hd-avatar-lg">${GiaoDien.maHoaHtml(chuCaiDau)}</span>
                  <div class="hd-drop-info">
                    <b>${GiaoDien.maHoaHtml(nguoiDung.fullName)}</b>
                    <small>${GiaoDien.maHoaHtml(nguoiDung.email || '')}</small>
                    <span class="hd-role">${GiaoDien.maHoaHtml(tenVaiTro)}</span>
                  </div>
                </div>
                <button role="menuitem" type="button" id="xem-tai-khoan" aria-haspopup="dialog"><i class="bi bi-person-circle"></i>Xem thông tin tài khoản</button>
                <a role="menuitem" href="/doi-mat-khau.html"><i class="bi bi-key"></i>Đổi mật khẩu</a>
                <button role="menuitem" class="danger" id="logout-btn" type="button"><i class="bi bi-box-arrow-right"></i>Đăng xuất</button>
              </div>
            </div>
          </div>
        </div>
      </header>

      <aside class="sidebar" id="sidebar">
        <nav class="nav" aria-label="Điều hướng chính"><small>Không gian làm việc</small>${dieuHuong.join('')}</nav>
      </aside>
      <div class="sidebar-overlay" id="sidebar-overlay"></div>
      <div class="main">
        <div class="content-wrap" id="content-slot"></div>

        <footer class="ft">
          <div class="ft-brand"><i class="bi bi-mortarboard-fill"></i><div>Hệ thống quản lý đề thi<small>© ${nam} · Hệ thống khảo thí</small></div></div>
        </footer>
        <button type="button" hidden id="to-top" aria-label="Về đầu trang" title="Về đầu trang"><i class="bi bi-arrow-up"></i></button>
        <dialog class="finder" aria-label="Tìm chức năng">
          <div class="finder-head">
            <h2><i class="bi bi-grid-fill"></i> Chọn chức năng</h2>
            <button type="button" class="btn-icon" aria-label="Đóng"><i class="bi bi-x-lg"></i></button>
          </div>
          <div class="finder-search"><i class="bi bi-search"></i>
            <input type="search" autofocus placeholder="Tìm theo tên chức năng…" aria-label="Tìm chức năng">
          </div>
          <nav aria-label="Chọn chức năng">${phimTat.join('')}</nav>
          <p hidden role="status">Không tìm thấy chức năng phù hợp.</p>
        </dialog>
      </div>`;

    // Đưa phần nội dung riêng của trang (<main id="content">) vào khung
    const noiDung = document.getElementById('content');
    document.body.prepend(khungTrang);
    khungTrang.querySelector('#content-slot').appendChild(noiDung);

    document.title = (tieuDe ? tieuDe + ' - ' : '') + 'Quản lý đề thi';
    BoCuc.ganSuKien(khungTrang);
    const giaoDien = khungTrang.querySelector('#theme');
    const ve = () => {
      const toiMau = localStorage.getItem('theme') === 'dark';
      document.documentElement.classList.toggle('dark', toiMau);
      giaoDien.innerHTML = toiMau ? '<i class="bi bi-sun"></i>' : '<i class="bi bi-moon-stars"></i>';
      giaoDien.title = toiMau ? 'Chế độ sáng' : 'Chế độ tối';
    };
    giaoDien.onclick = () => {
      localStorage.setItem('theme', document.documentElement.classList.contains('dark') ? 'light' : 'dark');
      ve();
    };
    ve();
    return nguoiDung;
  },

  // Chỉ bỏ qua cảnh báo của trình duyệt cho lần chuyển trang vừa được xác nhận.
  canhBaoRoiTrang(coThayDoi, truocKhiRoi = () => {}) {
    this.coThayDoi = coThayDoi;
    let daXacNhan = false;
    this.choPhepRoiTrang = () => {
      daXacNhan = true;
    };
    window.addEventListener('pageshow', () => {
      daXacNhan = false;
    });
    window.addEventListener('beforeunload', (e) => {
      const daHoi = daXacNhan;
      daXacNhan = false;
      if (daHoi || !coThayDoi()) return;
      truocKhiRoi();
      e.preventDefault();
      e.returnValue = '';
    });

    const khung = document.querySelector('.shell');
    khung.addEventListener('click', async (e) => {
      if (e.defaultPrevented || e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;
      const link = e.target.closest('a[href]');
      if (!link || link.hasAttribute('download') || (link.target && link.target !== '_self')) return;
      if (link.origin !== location.origin || !coThayDoi()) return;
      if (link.href.includes('#') && link.href.split('#')[0] === location.href.split('#')[0]) return;

      e.preventDefault();
      if (khung.inert) return;
      // Hộp tìm chức năng dùng showModal(), phải đóng trước khi hiện xác nhận.
      link.closest('dialog[open]')?.close();
      const dongY = await GiaoDien.xacNhan({
        title: 'Rời trang khi chưa lưu?',
        message: 'Đề thi có thay đổi chưa lưu lên máy chủ. Bạn có thể ở lại để lưu trước khi rời trang.',
        cancelText: 'Ở lại',
        confirmText: 'Rời trang',
        focusCancel: true
      });
      if (!dongY) return;
      truocKhiRoi();
      this.choPhepRoiTrang();
      location.assign(link.href);
    });
  },

  ganSuKien(khungTrang) {
    const thanhBen = khungTrang.querySelector('#sidebar');
    const lopPhu = khungTrang.querySelector('#sidebar-overlay');
    const danhSachMo = khungTrang.querySelector('#user-dropdown');
    const nutTaiKhoan = khungTrang.querySelector('#user-btn');

    const lenDau = khungTrang.querySelector('#to-top');
    const chanTrang = khungTrang.querySelector('.ft');
    const thanhLuu = khungTrang.querySelector('.summary-bar');
    function datNutLenDau() {
      if (window.scrollY < 240) {
        lenDau.hidden = true;
        return;
      }
      // Giữ nút phía trên cả chân trang và thanh lưu của màn hình soạn đề.
      const gioiHan = Math.min(
        window.innerHeight,
        chanTrang.getBoundingClientRect().top,
        thanhLuu?.getClientRects()[0]?.top ?? Infinity
      );
      lenDau.style.setProperty('--offset', window.innerHeight - gioiHan + 'px');
      lenDau.hidden = false;
    }
    lenDau.onclick = () => window.scrollTo({
      top: 0,
      behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth'
    });
    window.addEventListener('scroll', datNutLenDau, { passive: true });
    window.addEventListener('resize', datNutLenDau);
    const theoDoi = new ResizeObserver(datNutLenDau);
    theoDoi.observe(khungTrang.querySelector('#content-slot'));
    if (thanhLuu) theoDoi.observe(thanhLuu);
    datNutLenDau();


    const timChucNang = khungTrang.querySelector('.finder');
    const oNhap = timChucNang.querySelector('input');
    const lienKet = [...timChucNang.querySelectorAll('a')];
    const chuanHoa = (giaTri) =>
      giaTri
        .toLowerCase()
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '')
        .replace(/đ/g, 'd');
    const boLoc = () => {
      const cumTu = chuanHoa(oNhap.value.trim());
      lienKet.forEach((a) => (a.hidden = !chuanHoa(a.textContent).includes(cumTu)));
      timChucNang.querySelector('p').hidden = lienKet.some((a) => !a.hidden);
    };
    timChucNang.querySelector('button').onclick = () => timChucNang.close();
    timChucNang.addEventListener('click', (e) => {
      if (e.target !== timChucNang) return;
      const hop = timChucNang.getBoundingClientRect();
      if (e.clientX < hop.left || e.clientX > hop.right || e.clientY < hop.top || e.clientY > hop.bottom)
        timChucNang.close();
    });
    const hienTimKiem = () => {
      datThanhBen(false);
      datDanhSachMo(false);
      oNhap.value = '';
      boLoc();
      timChucNang.showModal();
    };
    oNhap.addEventListener('input', boLoc);
    timChucNang.addEventListener('keydown', (e) => {
      if (e.isComposing) return;
      if (e.key.startsWith('Arrow')) {
        if (e.target === oNhap && !['ArrowDown', 'ArrowUp'].includes(e.key)) return;
        const hienThiDuoc = lienKet.filter((a) => !a.hidden);
        if (!hienThiDuoc.length) return;
        const cacCot = getComputedStyle(timChucNang.querySelector('nav')).gridTemplateColumns.split(' ').length;
        const buoc = { ArrowRight: 1, ArrowLeft: -1, ArrowDown: cacCot, ArrowUp: -cacCot }[e.key];
        const chiSo = hienThiDuoc.indexOf(e.target);
        const tiepTheo = chiSo < 0 ? (buoc > 0 ? 0 : hienThiDuoc.length - 1) : chiSo + buoc;
        e.preventDefault();
        (hienThiDuoc[tiepTheo] || oNhap).focus();
        return;
      }
      if (e.key === 'Escape') {
        e.preventDefault();
        timChucNang.close();
        return;
      }
      if (e.key === 'Enter' && e.target === oNhap) {
        e.preventDefault();
        lienKet.find((a) => !a.hidden)?.click();
      }
    });
    khungTrang.querySelector('.quick-open').onclick = hienTimKiem;
    document.addEventListener('keydown', (e) => {
      if (
        e.key !== '/' ||
        e.ctrlKey ||
        e.metaKey ||
        e.altKey ||
        e.target.isContentEditable ||
        e.target.closest('input,textarea,select') ||
        document.querySelector('dialog[open],.modal-backdrop:not(.hidden)')
      )
        return;
      e.preventDefault();
      hienTimKiem();
    });

    const batTat = khungTrang.querySelector('#menu-toggle');
    const diDong = matchMedia('(max-width: 900px)');
    const datThanhBen = (mo) => {
      const nho = diDong.matches;
      const rutGon = !nho && localStorage.getItem('compactNav') === '1';
      khungTrang.classList.toggle('compact', rutGon);
      thanhBen.classList.toggle('open', nho && mo);
      thanhBen.inert = nho && !mo;
      lopPhu.classList.toggle('open', nho && mo);
      const nhan = nho ? (mo ? 'Đóng menu' : 'Mở menu') : rutGon ? 'Mở rộng menu' : 'Thu gọn menu';
      batTat.title = nhan;
      batTat.setAttribute('aria-label', nhan);
      batTat.setAttribute('aria-expanded', String(nho ? mo : !rutGon));
      batTat.firstElementChild.className = nho ? (mo ? 'bi bi-x-lg' : 'bi bi-list') : 'bi bi-layout-sidebar-inset';
    };
    datThanhBen(false);
    diDong.addEventListener('change', () => datThanhBen(false));
    const datDanhSachMo = (mo) => {
      danhSachMo.classList.toggle('open', mo);
      nutTaiKhoan.setAttribute('aria-expanded', mo ? 'true' : 'false');
    };

    batTat.addEventListener('click', () => {
      if (!diDong.matches)
        localStorage.setItem('compactNav', khungTrang.classList.contains('compact') ? '0' : '1');
      datThanhBen(!thanhBen.classList.contains('open'));
    });
    lopPhu.addEventListener('click', () => datThanhBen(false));

    nutTaiKhoan.addEventListener('click', (e) => {
      e.stopPropagation();
      datThanhBen(false);
      datDanhSachMo(!danhSachMo.classList.contains('open'));
    });
    danhSachMo.addEventListener('click', (e) => {
      // Cho liên kết đi qua bộ xử lý cảnh báo rời trang của khung.
      if (!e.target.closest('a[href]')) e.stopPropagation();
    });
    document.addEventListener('click', () => datDanhSachMo(false));
    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape') {
        datDanhSachMo(false);
        datThanhBen(false);
      }
    });

    khungTrang.querySelector('#xem-tai-khoan').addEventListener('click', () => {
      datDanhSachMo(false);
      nutTaiKhoan.focus({ preventScroll: true });
      xemTaiKhoan();
    });

    khungTrang.querySelector('#logout-btn').addEventListener('click', async () => {
      datDanhSachMo(false);
      const chuaLuu = BoCuc.coThayDoi?.();
      const thanhCong = await GiaoDien.xacNhan({
        title: 'Đăng xuất',
        message: chuaLuu
          ? 'Đăng xuất sẽ xóa bản nháp trong tab và làm mất các thay đổi chưa lưu. Bạn vẫn muốn đăng xuất?'
          : 'Bạn có chắc muốn đăng xuất?',
        focusCancel: chuaLuu,
        confirmText: 'Đăng xuất',
        danger: true
      });
      if (thanhCong) {
        try {
          await API.post('/api/auth/logout');
        } catch (loi) {
          GiaoDien.baoLoi(loi.message);
          return;
        }
        if (chuaLuu) BoCuc.choPhepRoiTrang();
        XacThuc.dangXuat();
      }
    });
  }
};

// Xem tại chỗ để giữ nguyên biểu mẫu hoặc đề đang soạn trên trang.
async function xemTaiKhoan() {
  const hop = document.createElement('dialog');
  hop.className = 'modal thong-tin-tai-khoan';
  hop.setAttribute('aria-labelledby', 'tieu-de-tai-khoan');
  hop.innerHTML = `
    <div class="modal-head" id="tieu-de-tai-khoan"><i class="bi bi-person-circle"></i>Thông tin tài khoản</div>
    <div class="chi-tiet-tai-khoan" aria-live="polite">Đang tải thông tin…</div>
    <form method="dialog" class="modal-foot"><button class="btn" autofocus>Đóng</button></form>`;
  const than = hop.querySelector('.chi-tiet-tai-khoan');
  hop.onclose = () => hop.remove();
  document.body.append(hop);
  hop.showModal();

  try {
    const toi = await API.get('/api/auth/me');
    if (!hop.open) return;
    const ds = document.createElement('dl');
    function them(nhan, giaTri) {
      const ten = document.createElement('dt');
      const muc = document.createElement('dd');
      ten.textContent = nhan;
      muc.textContent = giaTri || 'Chưa cập nhật';
      ds.append(ten, muc);
    }
    them('Họ và tên', toi.fullName);
    them('Email', toi.email);
    them('Vai trò', TEN_VAI_TRO[toi.role] || toi.role);
    than.replaceChildren(ds);
    if (toi.departmentId) {
      try {
        const boMon = await API.get('/api/departments/' + toi.departmentId);
        them('Khoa', boMon.tenKhoa);
        them('Bộ môn', boMon.name);
      } catch {
        them('Bộ môn', 'Chưa tải được thông tin đơn vị');
      }
    }
  } catch (loi) {
    than.textContent = loi.message || 'Không tải được thông tin tài khoản.';
  }
}
