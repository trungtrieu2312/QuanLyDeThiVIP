const toi = BoCuc.khoiTao({ title: 'Người dùng', roles: ['Admin'] });
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);
  const CAN_BO_MON = ['GiaoVien', 'TruongBoMon']; // 2 vai trò bắt buộc thuộc bộ môn
  const NHAN_VAI_TRO = { Admin: 'purple', GiaoVien: 'blue', TruongBoMon: 'amber', KhaoThi: 'green' };

  let danhSachNguoiDung = [];
  let cacVaiTro = [];
  let cacBoMon = [];
  let maDangSua = null; // null = đang thêm mới
  let maDatLai = null;
  let soYeuCau = 0; // chống kết quả cũ ghi đè kết quả mới khi gõ tìm kiếm nhanh

  const tenVaiTro = (ten) => TEN_VAI_TRO[ten] || ten;
  const tenBoMon = (id) => (cacBoMon.find((d) => d.id === id) || {}).name || '—';

  // ---------- Nạp danh mục cho các ô chọn ----------
  async function taiDanhMuc() {
    [cacVaiTro, cacBoMon] = await Promise.all([API.get('/api/users/roles'), API.get('/api/departments')]);

    const luaChonVaiTro = cacVaiTro
      .map(
        (r) => `<option value="${GiaoDien.maHoaHtml(r.name)}">${GiaoDien.maHoaHtml(tenVaiTro(r.name))}</option>`
      )
      .join('');
    $('f-role').innerHTML = '<option value="">Tất cả vai trò</option>' + luaChonVaiTro;
    $('u-role').innerHTML = '<option value="">-- Chọn vai trò --</option>' + luaChonVaiTro;

    const nhanBoMon = (d) => d.tenKhoa + ' · ' + d.name + (d.isActive ? '' : ' (đã ẩn)');
    const luaChonBoMon = cacBoMon
      .map((d) => `<option value="${d.id}">${GiaoDien.maHoaHtml(nhanBoMon(d))}</option>`)
      .join('');
    $('f-dept').innerHTML = '<option value="">Tất cả bộ môn</option>' + luaChonBoMon;
    const cacKhoa = new Map(cacBoMon.filter((d) => d.isActive).map((d) => [d.maKhoa, d.tenKhoa]));
    $('u-khoa').replaceChildren(
      new Option('Chọn khoa', ''),
      ...Array.from(cacKhoa, ([id, ten]) => new Option(ten, id))
    );
    $('u-khoa').onchange = () =>
      $('u-dept').replaceChildren(
        new Option('Chọn bộ môn', ''),
        ...cacBoMon
          .filter((d) => d.isActive && d.maKhoa === Number($('u-khoa').value))
          .map((d) => new Option(d.name, d.id))
      );
  }

  // ---------- Nạp danh sách người dùng ----------
  async function taiNguoiDung() {
    const soThuTu = ++soYeuCau;
    $('rows').innerHTML =
      `<tr><td colspan="6"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
    try {
      const duLieu = await API.get(
        '/api/users' +
          taoTruyVan({
            keyword: $('kw').value.trim(),
            role: $('f-role').value,
            departmentId: $('f-dept').value
          })
      );
      if (soThuTu !== soYeuCau) return; // đã có lần tải mới hơn, bỏ kết quả này
      danhSachNguoiDung = duLieu;
      hienThi();
    } catch (loiGapPhai) {
      if (soThuTu !== soYeuCau) return;
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiGapPhai.message)}</div></td></tr>`;
      $('summary').textContent = 'Không tải được dữ liệu';
    }
  }

  const dongTrongTrang = danhMuc(
    ['fullName', (u) => tenVaiTro(u.role), (u) => tenBoMon(u.departmentId), 'isLocked', 'lastLoginAt'],
    hienThi
  );
  function hienThi() {
    const dangLoc = $('kw').value.trim() || $('f-role').value || $('f-dept').value;
    $('summary').textContent = dangLoc
      ? `Tìm thấy ${danhSachNguoiDung.length} người dùng`
      : `Tổng cộng ${danhSachNguoiDung.length} người dùng`;

    if (danhSachNguoiDung.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-people"></i>Không có người dùng phù hợp</div></td></tr>`;
      return;
    }
    $('rows').innerHTML = dongTrongTrang(danhSachNguoiDung).map(taoHtmlDong).join('');
  }

  function taoHtmlDong(u) {
    const banThan = u.id === toi.id;
    const lamMo = 'style="opacity: .35; cursor: not-allowed"';

    const trangThai = u.isLocked
      ? '<span class="badge badge-red"><i class="bi bi-lock-fill"></i>Đã khóa</span>'
      : '<span class="badge badge-green"><i class="bi bi-check-circle"></i>Hoạt động</span>';
    const phaiDoi = u.mustChangePassword
      ? '<span class="badge badge-amber"><i class="bi bi-key"></i>Chờ đổi mật khẩu</span>'
      : '';

    return `
      <tr>
        <td>
          <div class="ho-so"><span class="person-mark">${GiaoDien.maHoaHtml(u.fullName.trim().split(/\s+/).at(-1).slice(0, 1).toUpperCase())}</span><div><b>${GiaoDien.maHoaHtml(u.fullName)}</b> ${banThan ? '<span class="badge badge-gray">Bạn</span>' : ''}
          <div class="text-muted" style="font-size: 13px">${GiaoDien.maHoaHtml(u.email)}</div></div></div>
        </td>
        <td><span class="badge badge-${NHAN_VAI_TRO[u.role] || 'gray'}">${GiaoDien.maHoaHtml(tenVaiTro(u.role))}</span></td>
        <td>${u.departmentId ? GiaoDien.maHoaHtml(tenBoMon(u.departmentId)) : '<span class="text-muted">—</span>'}</td>
        <td><div class="flex wrap gap-8">${trangThai}${phaiDoi}</div></td>
        <td>${u.lastLoginAt ? GiaoDien.dinhDangNgayGio(u.lastLoginAt) : '<span class="text-muted">Chưa đăng nhập</span>'}</td>
        <td class="actions">
          <button class="btn-icon" data-act="edit" data-id="${u.id}" title="Sửa"><i class="bi bi-pencil-square"></i></button>
          <button class="btn-icon" data-act="reset" data-id="${u.id}" title="Đặt lại mật khẩu"><i class="bi bi-key"></i></button>
          <button class="btn-icon" data-act="lock" data-id="${u.id}"
                  title="${banThan ? 'Không thể tự khóa chính mình' : u.isLocked ? 'Mở khóa' : 'Khóa tài khoản'}"
                  ${banThan ? 'disabled ' + lamMo : ''}>
            <i class="bi bi-${u.isLocked ? 'unlock' : 'lock'}"></i>
          </button>
        </td>
      </tr>`;
  }

  // ---------- Hộp thoại ----------
  const { moHopThoai, dongHopThoai } = GiaoDien;
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') {
      dongHopThoai('user-modal');
      dongHopThoai('reset-modal');
    }
  });

  // Chỉ hiện ô Bộ môn khi vai trò cần bộ môn
  function dongBoBoMon() {
    const can = CAN_BO_MON.includes($('u-role').value);
    $('u-dept-group').classList.toggle('hidden', !can);
    if (!can) $('u-dept').value = '';
  }
  $('u-role').addEventListener('change', dongBoBoMon);

  function moBieuMauNguoiDung(nguoiDung) {
    maDangSua = nguoiDung ? nguoiDung.id : null;
    const banThan = nguoiDung && nguoiDung.id === toi.id;

    $('um-title').textContent = nguoiDung ? 'Sửa người dùng' : 'Thêm người dùng';
    $('um-icon').className = 'bi bi-' + (nguoiDung ? 'pencil-square' : 'person-plus');

    $('u-name').value = nguoiDung ? nguoiDung.fullName : '';
    $('u-email').value = nguoiDung ? nguoiDung.email : '';
    $('u-email').disabled = !!nguoiDung; // API không cho đổi email
    $('u-email-hint').classList.toggle('hidden', !!nguoiDung);
    $('u-pass').value = '';
    $('u-pass-group').classList.toggle('hidden', !!nguoiDung); // chỉ nhập mật khẩu khi tạo mới

    $('u-role').value = nguoiDung ? nguoiDung.role : '';
    $('u-role').disabled = !!banThan; // không tự đổi vai trò của mình
    $('u-role-hint').classList.toggle('hidden', !banThan);
    $('u-khoa').value = cacBoMon.find((d) => d.id === nguoiDung?.departmentId)?.maKhoa || '';
    $('u-khoa').onchange();
    $('u-dept').value = nguoiDung && nguoiDung.departmentId ? String(nguoiDung.departmentId) : '';
    dongBoBoMon();

    moHopThoai('user-modal');
    $('u-name').focus();
  }

  $('add-btn').addEventListener('click', () => moBieuMauNguoiDung(null));

  $('user-form').addEventListener('submit', async (e) => {
    e.preventDefault();

    const hoTen = $('u-name').value.trim();
    const email = $('u-email').value.trim();
    const matKhau = $('u-pass').value;
    const vaiTro = $('u-role').value;
    const canBoMon = CAN_BO_MON.includes(vaiTro);
    const maBoMon = canBoMon && $('u-dept').value ? Number($('u-dept').value) : null;

    if (!hoTen) return GiaoDien.loiTruong('u-name', 'Vui lòng nhập họ và tên');
    if (!maDangSua) {
      if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) return GiaoDien.loiTruong('u-email', 'Email không hợp lệ');
      if (matKhau.length < 6) return GiaoDien.loiTruong('u-pass', 'Mật khẩu tối thiểu 6 ký tự');
    }
    if (!vaiTro) return GiaoDien.loiTruong('u-role', 'Vui lòng chọn vai trò');
    if (canBoMon && !maBoMon)
      return GiaoDien.loiTruong('u-dept', 'Giáo viên và Trưởng bộ môn phải thuộc một bộ môn');

    const nut = $('um-submit');
    GiaoDien.datTrangThaiTai(nut, true, 'Đang lưu...');
    try {
      if (maDangSua) {
        await API.put(`/api/users/${maDangSua}`, { fullName: hoTen, role: vaiTro, departmentId: maBoMon });
        GiaoDien.thanhCong('Đã cập nhật người dùng');
      } else {
        await API.post('/api/users', {
          fullName: hoTen,
          email,
          password: matKhau,
          role: vaiTro,
          departmentId: maBoMon
        });
        GiaoDien.thanhCong('Đã thêm người dùng');
      }
      dongHopThoai('user-modal');
      taiNguoiDung();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
    } finally {
      GiaoDien.datTrangThaiTai(nut, false);
    }
  });

  // ---------- Đặt lại mật khẩu ----------
  function moDatLai(nguoiDung) {
    maDatLai = nguoiDung.id;
    $('reset-name').textContent = nguoiDung.fullName;
    $('r-pass').value = '';
    moHopThoai('reset-modal');
    $('r-pass').focus();
  }

  $('reset-form').addEventListener('submit', async (e) => {
    e.preventDefault();
    const matKhauMoi = $('r-pass').value;
    if (matKhauMoi.length < 6) return GiaoDien.loiTruong('r-pass', 'Mật khẩu tối thiểu 6 ký tự');

    const nut = $('rm-submit');
    GiaoDien.datTrangThaiTai(nut, true, 'Đang lưu...');
    try {
      await API.put(`/api/users/${maDatLai}/reset-password`, { newPassword: matKhauMoi });
      GiaoDien.thanhCong('Đã đặt lại mật khẩu');
      dongHopThoai('reset-modal');
      taiNguoiDung();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
    } finally {
      GiaoDien.datTrangThaiTai(nut, false);
    }
  });

  // ---------- Khóa / mở khóa ----------
  async function doiKhoa(nguoiDung) {
    const dangKhoa = !nguoiDung.isLocked;
    const thanhCong = await GiaoDien.xacNhan({
      title: dangKhoa ? 'Khóa tài khoản' : 'Mở khóa tài khoản',
      message: dangKhoa
        ? `Khóa tài khoản của ${nguoiDung.fullName}? Người này sẽ không đăng nhập được nữa.`
        : `Mở khóa tài khoản của ${nguoiDung.fullName}?`,
      confirmText: dangKhoa ? 'Khóa' : 'Mở khóa',
      danger: dangKhoa
    });
    if (!thanhCong) return;

    try {
      await API.put(`/api/users/${nguoiDung.id}/lock`, { isLocked: dangKhoa });
      GiaoDien.thanhCong(dangKhoa ? 'Đã khóa tài khoản' : 'Đã mở khóa tài khoản');
      taiNguoiDung();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
    }
  }

  // ---------- Bấm nút trong bảng (gom một chỗ cho mọi dòng) ----------
  $('rows').addEventListener('click', (e) => {
    const nut = e.target.closest('button[data-act]');
    if (!nut || nut.disabled) return;
    const nguoiDung = danhSachNguoiDung.find((u) => u.id === Number(nut.dataset.id));
    if (!nguoiDung) return;

    if (nut.dataset.act === 'edit') moBieuMauNguoiDung(nguoiDung);
    else if (nut.dataset.act === 'reset') moDatLai(nguoiDung);
    else if (nut.dataset.act === 'lock') doiKhoa(nguoiDung);
  });

  // ---------- Tìm kiếm và lọc ----------
  $('kw').addEventListener('input', GiaoDien.triHoan(taiNguoiDung, 300));
  $('f-role').addEventListener('change', taiNguoiDung);
  $('f-dept').addEventListener('change', taiNguoiDung);
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    $('f-role').value = '';
    $('f-dept').value = '';
    taiNguoiDung();
  });

  // ---------- Chạy lần đầu ----------
  taiDanhMuc()
    .then(taiNguoiDung)
    .catch((loiGapPhai) => {
      GiaoDien.baoLoi(loiGapPhai.message);
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiGapPhai.message)}</div></td></tr>`;
    });
}
