const toi = BoCuc.khoiTao({ title: 'Bộ môn', roles: ['Admin'] });
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);
  let cacBoMon = [];
  let soMonHoc = {}; // { departmentId: số môn đang hoạt động }
  let maDangSua = null; // null = thêm mới
  let boMonPhuTrach = null; // bộ môn đang gán Trưởng bộ môn

  const DANG_TAI = `<tr><td colspan="7"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
  const dongLoi = (loiNhan) =>
    `<tr><td colspan="7"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiNhan)}</div></td></tr>`;

  // ---------- Nạp dữ liệu ----------
  async function taiDuLieu() {
    $('rows').innerHTML = DANG_TAI;
    try {
      const [danhSachBoMon, cacMonHoc, cacKhoa] = await Promise.all([
        API.get('/api/departments'),
        API.get('/api/subjects' + taoTruyVan({ onlyActive: true })),
        API.get('/api/khoa')
      ]);
      cacBoMon = danhSachBoMon;
      $('d-khoa').replaceChildren(
        new Option('Chọn khoa', ''),
        ...cacKhoa.filter((k) => k.hoatDong).map((k) => new Option(k.ten, k.id))
      );
      soMonHoc = {};
      cacMonHoc.forEach((s) => {
        soMonHoc[s.departmentId] = (soMonHoc[s.departmentId] || 0) + 1;
      });
      hienThi();
    } catch (loiGapPhai) {
      $('rows').innerHTML = dongLoi(loiGapPhai.message);
      $('summary').textContent = 'Không tải được dữ liệu';
    }
  }

  function daLoc() {
    const tuKhoaTimKiem = $('kw').value.trim().toLowerCase();
    const trangThaiDe = $('f-status').value;
    return cacBoMon.filter(
      (d) =>
        (!tuKhoaTimKiem ||
          d.tenKhoa.toLowerCase().includes(tuKhoaTimKiem) ||
          d.code.toLowerCase().includes(tuKhoaTimKiem) ||
          d.name.toLowerCase().includes(tuKhoaTimKiem)) &&
        (!trangThaiDe || (trangThaiDe === 'active') === d.isActive)
    );
  }

  const dongTrongTrang = danhMuc(
    ['code', 'name', 'tenKhoa', 'headUserName', (d) => soMonHoc[d.id] || 0, 'isActive'],
    hienThi
  );
  function hienThi() {
    const danhSach = daLoc();
    $('summary').textContent =
      danhSach.length === cacBoMon.length
        ? `Tổng cộng ${cacBoMon.length} bộ môn`
        : `Hiển thị ${danhSach.length} / ${cacBoMon.length} bộ môn`;

    if (danhSach.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="7"><div class="empty"><i class="bi bi-diagram-3"></i>Không có bộ môn phù hợp</div></td></tr>`;
      return;
    }
    $('rows').innerHTML = dongTrongTrang(danhSach).map(taoHtmlDong).join('');
  }

  function taoHtmlDong(d) {
    const truongBoMon = d.headUserName
      ? `<i class="bi bi-person-check" style="color: var(--success)"></i> ${GiaoDien.maHoaHtml(d.headUserName)}`
      : '<span class="badge badge-amber"><i class="bi bi-exclamation-triangle"></i>Chưa gán</span>';
    const trangThai = d.isActive
      ? '<span class="badge badge-green"><i class="bi bi-check-circle"></i>Hoạt động</span>'
      : '<span class="badge badge-gray"><i class="bi bi-eye-slash"></i>Đã ẩn</span>';

    return `
      <tr>
        <td><b>${GiaoDien.maHoaHtml(d.code)}</b></td>
        <td>${GiaoDien.maHoaHtml(d.name)}</td>
        <td>${GiaoDien.maHoaHtml(d.tenKhoa)}</td><td>${truongBoMon}</td>
        <td>${soMonHoc[d.id] || 0}</td>
        <td>${trangThai}</td>
        <td class="actions">
          <button class="btn-icon" data-act="edit" data-id="${d.id}" title="Sửa"><i class="bi bi-pencil-square"></i></button>
          <button class="btn-icon" data-act="head" data-id="${d.id}" title="Gán Trưởng bộ môn"><i class="bi bi-person-badge"></i></button>
          <button class="btn-icon" data-act="active" data-id="${d.id}" title="${d.isActive ? 'Ẩn bộ môn' : 'Kích hoạt lại'}">
            <i class="bi bi-${d.isActive ? 'eye-slash' : 'eye'}"></i>
          </button>
        </td>
      </tr>`;
  }

  // ---------- Hộp thoại ----------
  const { moHopThoai, dongHopThoai } = GiaoDien;
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') {
      dongHopThoai('dept-modal');
      dongHopThoai('head-modal');
    }
  });

  // ---------- Thêm / Sửa ----------
  function moBieuMau(boMon) {
    maDangSua = boMon ? boMon.id : null;
    $('dm-title').textContent = boMon ? 'Sửa bộ môn' : 'Thêm bộ môn';
    $('d-code').value = boMon ? boMon.code : '';
    $('d-khoa').value = boMon?.maKhoa || '';
    $('d-name').value = boMon ? boMon.name : '';
    moHopThoai('dept-modal');
    $('d-code').focus();
  }
  $('add-btn').addEventListener('click', () => moBieuMau(null));

  $('dept-form').addEventListener('submit', async (e) => {
    e.preventDefault();
    const maKhoa = Number($('d-khoa').value);
    if (!maKhoa) return GiaoDien.loiTruong('d-khoa', 'Hãy chọn khoa đang hoạt động');
    const ma = $('d-code').value.trim();
    const ten = $('d-name').value.trim();
    if (!ma) return GiaoDien.loiTruong('d-code', 'Vui lòng nhập mã bộ môn');
    if (!ten) return GiaoDien.loiTruong('d-name', 'Vui lòng nhập tên bộ môn');

    const nut = $('dm-submit');
    GiaoDien.datTrangThaiTai(nut, true, 'Đang lưu...');
    try {
      if (maDangSua) {
        await API.put(`/api/departments/${maDangSua}`, { code: ma, name: ten, maKhoa });
        GiaoDien.thanhCong('Đã cập nhật bộ môn');
      } else {
        await API.post('/api/departments', { code: ma, name: ten, maKhoa });
        GiaoDien.thanhCong('Đã thêm bộ môn');
      }
      dongHopThoai('dept-modal');
      taiDuLieu();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
    } finally {
      GiaoDien.datTrangThaiTai(nut, false);
    }
  });

  // ---------- Gán Trưởng bộ môn ----------
  async function moChonTruongBoMon(boMon) {
    boMonPhuTrach = boMon;
    $('h-dept').textContent = boMon.name;
    $('h-empty').classList.add('hidden');
    $('h-select').innerHTML = '<option value="">Đang tải...</option>';
    $('h-select').disabled = true;
    $('hm-submit').disabled = true;
    moHopThoai('head-modal');

    try {
      const danhSachNguoiDung = await API.get(
        '/api/users' + taoTruyVan({ role: 'TruongBoMon', departmentId: boMon.id })
      );
      // Bỏ người bị khóa, trừ khi đó đang là Trưởng bộ môn hiện tại (để còn thấy mà gỡ)
      const danhSach = danhSachNguoiDung.filter((u) => !u.isLocked || u.id === boMon.headUserId);

      $('h-select').innerHTML =
        '<option value="">-- Chưa gán --</option>' +
        danhSach
          .map(
            (u) =>
              `<option value="${u.id}">${GiaoDien.maHoaHtml(u.fullName)} (${GiaoDien.maHoaHtml(u.email)})${u.isLocked ? ' - đã khóa' : ''}</option>`
          )
          .join('');
      $('h-select').value = boMon.headUserId ? String(boMon.headUserId) : '';
      $('h-empty').classList.toggle('hidden', danhSach.length > 0);
      $('h-select').disabled = false;
      $('hm-submit').disabled = false;
    } catch (loiGapPhai) {
      dongHopThoai('head-modal');
      GiaoDien.baoLoi(loiGapPhai.message);
    }
  }

  $('head-form').addEventListener('submit', async (e) => {
    e.preventDefault();
    const giaTri = $('h-select').value;
    const maNguoiDung = giaTri ? Number(giaTri) : null;

    const nut = $('hm-submit');
    GiaoDien.datTrangThaiTai(nut, true, 'Đang lưu...');
    try {
      await API.put(`/api/departments/${boMonPhuTrach.id}/head`, { userId: maNguoiDung });
      GiaoDien.thanhCong(maNguoiDung ? 'Đã gán Trưởng bộ môn' : 'Đã bỏ gán Trưởng bộ môn');
      dongHopThoai('head-modal');
      taiDuLieu();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
    } finally {
      GiaoDien.datTrangThaiTai(nut, false);
    }
  });

  // ---------- Ẩn / kích hoạt ----------
  async function doiHoatDong(boMon) {
    const dangAn = boMon.isActive;
    const thanhCong = await GiaoDien.xacNhan({
      title: dangAn ? 'Ẩn bộ môn' : 'Kích hoạt bộ môn',
      message: dangAn
        ? `Ẩn bộ môn "${boMon.name}"? Bộ môn chỉ ẩn được khi không còn môn học nào đang hoạt động.`
        : `Kích hoạt lại bộ môn "${boMon.name}"?`,
      confirmText: dangAn ? 'Ẩn' : 'Kích hoạt',
      danger: dangAn
    });
    if (!thanhCong) return;

    try {
      await API.put(`/api/departments/${boMon.id}/active`, { isActive: !dangAn });
      GiaoDien.thanhCong(dangAn ? 'Đã ẩn bộ môn' : 'Đã kích hoạt bộ môn');
      taiDuLieu();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
    }
  }

  // ---------- Bấm nút trong bảng ----------
  $('rows').addEventListener('click', (e) => {
    const nut = e.target.closest('button[data-act]');
    if (!nut) return;
    const boMon = cacBoMon.find((d) => d.id === Number(nut.dataset.id));
    if (!boMon) return;

    if (nut.dataset.act === 'edit') moBieuMau(boMon);
    else if (nut.dataset.act === 'head') moChonTruongBoMon(boMon);
    else if (nut.dataset.act === 'active') doiHoatDong(boMon);
  });

  $('kw').addEventListener('input', GiaoDien.triHoan(hienThi, 200));
  $('f-status').addEventListener('change', hienThi);

  taiDuLieu();
}
