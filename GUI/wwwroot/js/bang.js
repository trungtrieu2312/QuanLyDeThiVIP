// ================== NHÃN HIỂN THỊ ==================
const Nhan = {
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
    Logout: { text: 'Đăng xuất', cls: 'gray', icon: 'box-arrow-right' },
    ...Object.fromEntries(
      Object.entries({
        TaoBoMon: 'Tạo bộ môn',
        SuaBoMon: 'Sửa bộ môn',
        DatTruongBoMon: 'Gán trưởng bộ môn',
        TrangThaiBoMon: 'Trạng thái bộ môn',
        TaoDotThi: 'Tạo đợt thi',
        SuaDotThi: 'Sửa đợt thi',
        TrangThaiDotThi: 'Đóng/mở đợt thi',
        TaoMon: 'Tạo môn học',
        SuaMon: 'Sửa môn học',
        TrangThaiMon: 'Trạng thái môn học',
        XemNhatKy: 'Xem nhật ký',
        XemLichSuIn: 'Xem lịch sử in',
        XemLichSu: 'Xem lịch sử xử lý',
        TaoDe: 'Tạo đề',
        SuaDe: 'Sửa đề',
        GuiDuyet: 'Gửi duyệt',
        DuyetDe: 'Duyệt đề',
        TraDe: 'Yêu cầu sửa',
        KiemTraIn: 'Kiểm tra in',
        SanSangIn: 'Sẵn sàng in',
        XemDe: 'Xem hồ sơ đề',
        TaiLenPdf: 'Tải lên PDF',
        XemPdf: 'Xem PDF',
        XemDapAn: 'Xem đáp án',
        LuuKhoa: 'Lưu khoa',
        TrangThaiKhoa: 'Trạng thái khoa'
      }).map(([ma, ten]) => [ma, { text: ten, cls: 'blue', icon: 'journal-text' }])
    ),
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
  taoNhan(bangTra, khoa) {
    const m = bangTra[khoa] || { text: khoa, cls: 'gray', icon: 'dot' };
    return `<span class="badge badge-${m.cls}"><i class="bi bi-${m.icon}"></i>${GiaoDien.maHoaHtml(m.text)}</span>`;
  },

  vanBan(bangTra, khoa) {
    return (bangTra[khoa] && bangTra[khoa].text) || khoa;
  }
};

// ================== THANH PHÂN TRANG ==================
// Hiển thị các trang và gọi hàm khiThayDoi khi chọn trang khác.
const PhanTrang = {
  hienThi(phanTu, { page: trang, pageSize: kichThuocTrang, total: tongSoDong }, khiThayDoi) {
    if (!tongSoDong) {
      phanTu.innerHTML = '';
      return;
    }

    const cacTrang = Math.max(1, Math.ceil(tongSoDong / kichThuocTrang));
    const tu = (trang - 1) * kichThuocTrang + 1;
    const den = Math.min(tongSoDong, trang * kichThuocTrang);

    // Chỉ hiện trang đầu, trang cuối và các trang sát trang hiện tại
    const cacSo = [...new Set([1, cacTrang, trang - 1, trang, trang + 1])]
      .filter((n) => n >= 1 && n <= cacTrang)
      .sort((a, b) => a - b);

    let cacNut = '';
    let truoc = 0;
    for (const n of cacSo) {
      if (truoc && n - truoc > 1) cacNut += '<span class="text-muted">…</span>';
      cacNut += `<button class="btn btn-sm ${n === trang ? '' : 'btn-secondary'}" data-p="${n}">${n}</button>`;
      truoc = n;
    }

    phanTu.innerHTML = `
      <div>Hiển thị ${tu}–${den} / ${tongSoDong}</div>
      <div class="pages">
        <button class="btn btn-secondary btn-sm" data-p="${trang - 1}" ${trang <= 1 ? 'disabled' : ''} aria-label="Trang trước"><i class="bi bi-chevron-left"></i></button>
        ${cacNut}
        <button class="btn btn-secondary btn-sm" data-p="${trang + 1}" ${trang >= cacTrang ? 'disabled' : ''} aria-label="Trang sau"><i class="bi bi-chevron-right"></i></button>
      </div>`;

    phanTu.onclick = (e) => {
      const nut = e.target.closest('button[data-p]');
      if (!nut || nut.disabled) return;
      const p = Number(nut.dataset.p);
      if (p >= 1 && p <= cacTrang && p !== trang) khiThayDoi(p);
    };
  }
};
// Sắp xếp mảng trước khi phân trang. Hai bảng nhật ký phía máy chủ chỉ đổi cỡ trang.
function dieuKhienBang(cacCot, veLai, kichThuoc = 15) {
  const truongBoMon = document.querySelector('.table thead');
  const thanh = document.querySelector('.toolbar');
  const dieuKhien = document.createElement('label');
  dieuKhien.className = 'line-limit';
  dieuKhien.innerHTML =
    'Số dòng <select aria-label="Số dòng mỗi trang">' +
    [10, 15, 20, 30, 50].map((n) => `<option ${n === kichThuoc ? 'selected' : ''}>${n}</option>`).join('') +
    '</select>';
  (thanh || truongBoMon.closest('.table-wrap').parentElement).append(dieuKhien);
  let sapXep = -1,
    huong = 1;
  dieuKhien.querySelector('select').onchange = (e) => {
    kichThuoc = Number(e.target.value);
    veLai(kichThuoc);
  };
  const boSoSanh = new Intl.Collator('vi', { numeric: true, sensitivity: 'base' });
  const tieuDeYeuCau = [...truongBoMon.querySelectorAll('th')];
  cacCot.forEach((truong, i) => {
    const oTieuDe = tieuDeYeuCau[i],
      nut = document.createElement('button');
    nut.type = 'button';
    nut.textContent = oTieuDe.textContent.trim();
    nut.className = 'sort-key';
    nut.title = 'Sắp xếp theo ' + nut.textContent;
    nut.onclick = () => {
      huong = sapXep === i ? -huong : 1;
      sapXep = i;
      tieuDeYeuCau.forEach((x) => x.removeAttribute('aria-sort'));
      oTieuDe.setAttribute('aria-sort', huong === 1 ? 'ascending' : 'descending');
      veLai(kichThuoc);
    };
    oTieuDe.replaceChildren(nut);
  });
  const danhDau = () =>
    thanh?.querySelectorAll('.form-control').forEach((x) => x.classList.toggle('filtered', !!x.value));
  thanh?.addEventListener('input', danhDau);
  const cacDong = document.getElementById('rows');
  new MutationObserver(danhDau).observe(cacDong, { childList: true });
  return (duLieu) => {
    if (sapXep < 0) return duLieu;
    const truong = cacCot[sapXep];
    const lay = typeof truong === 'function' ? truong : (r) => r[truong];
    return [...duLieu].sort((a, b) => huong * boSoSanh.compare(lay(a) ?? '', lay(b) ?? ''));
  };
}

function danhMuc(cacCot, hienThi) {
  const boPhanTrang = document.createElement('div');
  boPhanTrang.className = 'pagination';
  document.querySelector('.table-wrap').after(boPhanTrang);
  let trang = 1,
    kichThuoc = 15;
  const thuTu = dieuKhienBang(cacCot, (n) => {
    kichThuoc = n;
    trang = 1;
    hienThi();
  });
  document.querySelector('.toolbar').addEventListener('input', () => (trang = 1));
  document.getElementById('clear-filter')?.addEventListener('click', () => (trang = 1));
  const cacDong = document.getElementById('rows');
  new MutationObserver(() => {
    if (cacDong.querySelector('td[colspan]')) boPhanTrang.replaceChildren();
  }).observe(cacDong, { childList: true });
  return (duLieu) => {
    trang = Math.min(trang, Math.max(1, Math.ceil(duLieu.length / kichThuoc)));
    PhanTrang.hienThi(boPhanTrang, { page: trang, pageSize: kichThuoc, total: duLieu.length }, (p) => {
      trang = p;
      hienThi();
    });
    return thuTu(duLieu).slice((trang - 1) * kichThuoc, trang * kichThuoc);
  };
}
