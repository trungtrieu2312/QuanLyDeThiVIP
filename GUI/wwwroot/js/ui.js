const GiaoDien = {
  moHopThoai(id) {
    const hopThoaiMo = document.getElementById(id);
    hopThoaiMo.querySelectorAll('form').forEach((f) => bieuMauDaSua.delete(f));
    hopThoaiMo.querySelectorAll('[aria-invalid]').forEach(xoaPhanHoi);
    hopThoaiMo.classList.remove('hidden');
  },
  dongHopThoai(id) {
    document.getElementById(id).classList.add('hidden');
  },

  // QUAN TRỌNG: luôn dùng hàm này khi chèn dữ liệu từ API vào innerHTML,
  // nếu không, nội dung có chứa thẻ HTML/script sẽ chạy trên trình duyệt người xem
  maHoaHtml(giaTri) {
    return String(giaTri ?? '').replace(
      /[&<>"']/g,
      (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]
    );
  },

  // ---------- Ngày giờ ----------
  themSoKhong(n) {
    return String(n).padStart(2, '0');
  },

  sangNgay(s) {
    if (!s) return null;
    const d = new Date(s);
    return isNaN(d) ? null : d;
  },

  dinhDangNgay(s) {
    const d = GiaoDien.sangNgay(s);
    return d
      ? `${GiaoDien.themSoKhong(d.getDate())}/${GiaoDien.themSoKhong(d.getMonth() + 1)}/${d.getFullYear()}`
      : '—';
  },

  dinhDangNgayGio(s, hienGiay = false) {
    const d = GiaoDien.sangNgay(s);
    return d
      ? `${GiaoDien.dinhDangNgay(s)} ${GiaoDien.themSoKhong(d.getHours())}:${GiaoDien.themSoKhong(d.getMinutes())}${hienGiay ? ':' + GiaoDien.themSoKhong(d.getSeconds()) : ''}`
      : '—';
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

  nhanTrangThai(trangThai) {
    const s = GiaoDien.STATUS[trangThai] || { text: trangThai, cls: 'gray', icon: 'question-circle' };
    return `<span class="badge badge-${s.cls}"><i class="bi bi-${s.icon}"></i>${GiaoDien.maHoaHtml(s.text)}</span>`;
  },

  // ---------- Thông báo nổi ----------
  thongBaoNhanh(thongBao, loai = 'info') {
    let hop = document.getElementById('toast-box');
    if (!hop) {
      hop = document.createElement('div');
      hop.id = 'toast-box';
      document.body.appendChild(hop);
    }
    const cacBieuTuong = { success: 'check-circle-fill', error: 'x-circle-fill', info: 'info-circle-fill' };
    const phanTu = document.createElement('div');
    phanTu.className = `toast toast-${loai}`;
    phanTu.innerHTML = `<i class="bi bi-${cacBieuTuong[loai] || cacBieuTuong.info}"></i><div>${GiaoDien.maHoaHtml(thongBao)}</div>`;
    hop.appendChild(phanTu);
    setTimeout(() => phanTu.remove(), loai === 'error' ? 6000 : 3500);
  },
  thanhCong(thongBao) {
    GiaoDien.thongBaoNhanh(thongBao, 'success');
  },
  baoLoi(thongBao) {
    GiaoDien.thongBaoNhanh(thongBao, 'error');
  },

  // ---------- Hộp thoại xác nhận: const thanhCong = await GiaoDien.xacNhan({...}) ----------
  xacNhan({
    title: tieuDe = 'Xác nhận',
    message: thongBao = '',
    confirmText: chuXacNhan = 'Đồng ý',
    cancelText: chuHuy = 'Hủy',
    danger: nguyHiem = false,
    focusCancel: uuTienHuy = false,
    explicit: batBuocChon = false
  } = {}) {
    return new Promise((traKetQua) => {
      const khung = document.createElement('div');
      khung.className = 'modal-backdrop';
      khung.innerHTML = `
        <div class="modal" role="dialog" aria-modal="true" aria-label="${GiaoDien.maHoaHtml(tieuDe)}">
          <div class="modal-head">
            <i class="bi bi-${nguyHiem ? 'exclamation-triangle-fill' : 'question-circle-fill'}"
               style="color: var(--${nguyHiem ? 'danger' : 'primary'})"></i>
            ${GiaoDien.maHoaHtml(tieuDe)}
          </div>
          <div class="modal-body">${GiaoDien.maHoaHtml(thongBao)}</div>
          <div class="modal-foot">
            <button class="btn btn-secondary" data-r="0">${GiaoDien.maHoaHtml(chuHuy)}</button>
            <button class="btn ${nguyHiem ? 'btn-danger' : ''}" data-r="1">${GiaoDien.maHoaHtml(chuXacNhan)}</button>
          </div>
        </div>`;

      const truocDo = document.activeElement;
      const nen = uuTienHuy ? [...document.querySelectorAll('.shell:not([inert]), .modal-backdrop:not(.hidden, [inert])')] : [];
      nen.forEach((el) => (el.inert = true));
      const khiNhanPhim = (e) => {
        if (e.key !== 'Escape' || khung !== [...document.querySelectorAll('.modal-backdrop:not(.hidden)')].at(-1)) return;
        // Esc chỉ tác động lên hộp thoại trên cùng, không đóng biểu mẫu bên dưới.
        e.preventDefault();
        e.stopImmediatePropagation();
        if (!batBuocChon) dong(false);
      };
      const dong = (ketQua) => {
        window.removeEventListener('keydown', khiNhanPhim, true);
        khung.remove();
        nen.forEach((el) => (el.inert = false));
        if (uuTienHuy) truocDo?.focus({ preventScroll: true });
        traKetQua(ketQua);
      };

      khung.addEventListener('click', (e) => {
        if (!batBuocChon && e.target === khung) return dong(false); // bấm ra ngoài = hủy
        const nut = e.target.closest('[data-r]');
        if (nut) dong(nut.dataset.r === '1');
      });
      window.addEventListener('keydown', khiNhanPhim, true);
      document.body.appendChild(khung);
      khung.querySelector(uuTienHuy ? '[data-r="0"]' : '[data-r="1"]').focus();
    });
  },

  // ---------- Nút đang xử lý ----------
  datTrangThaiTai(nut, dangTai, vanBan = 'Đang xử lý...') {
    if (dangTai) {
      nut.dataset.html = nut.innerHTML;
      nut.disabled = true;
      nut.innerHTML = `<span class="spinner"></span> ${GiaoDien.maHoaHtml(vanBan)}`;
    } else {
      nut.disabled = false;
      if (nut.dataset.html !== undefined) nut.innerHTML = nut.dataset.html;
    }
  },

  triHoan(ham, miliGiay = 300) {
    let henGio;
    return (...thamSo) => {
      clearTimeout(henGio);
      henGio = setTimeout(() => ham(...thamSo), miliGiay);
    };
  }
};

// Nút con mắt hiện/ẩn mật khẩu (dùng chung cho mọi trang): <button type="button" class="btn-icon pw-toggle">
document.addEventListener('click', (e) => {
  const nut = e.target.closest('.pw-toggle');
  if (!nut) return;
  const oNhap = nut.closest('.input-icon').querySelector('input');
  const hien = oNhap.type === 'password';
  oNhap.type = hien ? 'text' : 'password';
  nut.innerHTML = `<i class="bi bi-eye${hien ? '-slash' : ''}"></i>`;
});

// Các nút Hủy và Đóng khai báo id hộp thoại trong data-close.
document.addEventListener('click', (suKien) => {
  const nutBam = suKien.target.closest('[data-close]');
  if (nutBam) GiaoDien.dongHopThoai(nutBam.dataset.close);
});

function xoaPhanHoi(truong) {
  truong.removeAttribute('aria-invalid');
  truong.removeAttribute('aria-errormessage');
  document.getElementById('feedback-' + truong.id)?.remove();
}
GiaoDien.loiTruong = (id, thongBao) => {
  const truong = document.getElementById(id);
  if (!truong) return GiaoDien.baoLoi(thongBao);
  xoaPhanHoi(truong);
  const goiY = document.createElement('div');
  goiY.className = 'field-error';
  goiY.id = 'feedback-' + id;
  goiY.setAttribute('role', 'alert');
  goiY.textContent = thongBao;
  (truong.closest('.input-icon') || truong).after(goiY);
  truong.setAttribute('aria-invalid', 'true');
  truong.setAttribute('aria-errormessage', goiY.id);
  truong.focus();
};
document.addEventListener('input', (e) => {
  if (e.target.hasAttribute('aria-invalid')) xoaPhanHoi(e.target);
});

// Hủy bằng nút hoặc phím Escape đều phải kiểm tra nội dung chưa lưu.
const bieuMauDaSua = new WeakSet();
document.addEventListener('input', (e) => {
  const bieuMau = e.target.closest('.modal form');
  if (bieuMau) bieuMauDaSua.add(bieuMau);
});
async function xacNhanHuy(e, hopThoaiMo) {
  const bieuMau = hopThoaiMo?.querySelector('form');
  if (!bieuMau || !bieuMauDaSua.has(bieuMau)) return;
  e.preventDefault();
  e.stopImmediatePropagation();
  if (hopThoaiMo.inert) return;
  const dongY = await GiaoDien.xacNhan({
    title: 'Bỏ thay đổi chưa lưu?',
    message: 'Nếu đóng biểu mẫu, bạn sẽ mất những thay đổi vừa nhập.',
    cancelText: 'Tiếp tục sửa',
    confirmText: 'Bỏ thay đổi',
    danger: true,
    focusCancel: true
  });
  if (dongY) {
    bieuMauDaSua.delete(bieuMau);
    hopThoaiMo.classList.add('hidden');
  }
}
document.addEventListener(
  'click',
  (e) => {
    const nutBam = e.target.closest('[data-close]');
    if (nutBam) xacNhanHuy(e, document.getElementById(nutBam.dataset.close));
  },
  true
);
document.addEventListener(
  'keydown',
  (e) => {
    if (e.key !== 'Escape' || document.querySelector('dialog[open]')) return;
    xacNhanHuy(e, [...document.querySelectorAll('.modal-backdrop:not(.hidden)')].at(-1));
  },
  true
);
