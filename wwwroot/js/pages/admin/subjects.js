const toi = BoCuc.khoiTao({ title: 'Môn học', roles: ['Admin'] });
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);
  let cacMonHoc = [];
  let cacBoMon = [];
  let maDangSua = null;
  let soYeuCau = 0;

  const DANG_TAI = `<tr><td colspan="5"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;

  // ---------- Nạp danh sách bộ môn cho các ô chọn ----------
  async function taiBoMon() {
    cacBoMon = await API.get('/api/departments');
    const tuyChon = cacBoMon
      .map((d) => `<option value="${d.id}">${GiaoDien.maHoaHtml(d.name)}${d.isActive ? '' : ' (đã ẩn)'}</option>`)
      .join('');
    $('f-dept').innerHTML = '<option value="">Tất cả bộ môn</option>' + tuyChon;
  }

  // Ô chọn bộ môn trong form: chỉ bộ môn đang hoạt động, riêng khi sửa thì giữ cả bộ môn hiện tại
  function dienBoMon(maHienTai) {
    const danhSach = cacBoMon.filter((d) => d.isActive || d.id === maHienTai);
    $('s-dept').innerHTML =
      '<option value="">-- Chọn bộ môn --</option>' +
      danhSach
        .map(
          (d) => `<option value="${d.id}">${GiaoDien.maHoaHtml(d.name)}${d.isActive ? '' : ' (đã ẩn)'}</option>`
        )
        .join('');
  }

  // ---------- Nạp môn học (tìm kiếm và lọc bộ môn do server làm, lọc trạng thái làm ở trình duyệt) ----------
  async function taiDuLieu() {
    const soThuTu = ++soYeuCau;
    $('rows').innerHTML = DANG_TAI;
    try {
      const duLieu = await API.get(
        '/api/subjects' +
          taoTruyVan({
            keyword: $('kw').value.trim(),
            departmentId: $('f-dept').value
          })
      );
      if (soThuTu !== soYeuCau) return;
      cacMonHoc = duLieu;
      hienThi();
    } catch (loiGapPhai) {
      if (soThuTu !== soYeuCau) return;
      $('rows').innerHTML =
        `<tr><td colspan="5"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiGapPhai.message)}</div></td></tr>`;
      $('summary').textContent = 'Không tải được dữ liệu';
    }
  }

  const dongTrongTrang = danhMuc(['code', 'name', 'departmentName', 'isActive'], hienThi);
  function hienThi() {
    const trangThaiDe = $('f-status').value;
    const danhSach = cacMonHoc.filter((s) => !trangThaiDe || (trangThaiDe === 'active') === s.isActive);
    const dangLoc = $('kw').value.trim() || $('f-dept').value || trangThaiDe;

    $('summary').textContent = dangLoc
      ? `Tìm thấy ${danhSach.length} môn học`
      : `Tổng cộng ${danhSach.length} môn học`;

    if (danhSach.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="5"><div class="empty"><i class="bi bi-book"></i>Không có môn học phù hợp</div></td></tr>`;
      return;
    }
    $('rows').innerHTML = dongTrongTrang(danhSach)
      .map(
        (s) => `
      <tr>
        <td><b>${GiaoDien.maHoaHtml(s.code)}</b></td>
        <td>${GiaoDien.maHoaHtml(s.name)}</td>
        <td>${GiaoDien.maHoaHtml(s.departmentName)}</td>
        <td>${
          s.isActive
            ? '<span class="badge badge-green"><i class="bi bi-check-circle"></i>Hoạt động</span>'
            : '<span class="badge badge-gray"><i class="bi bi-eye-slash"></i>Đã ẩn</span>'
        }</td>
        <td class="actions">
          <button class="btn-icon" data-act="edit" data-id="${s.id}" title="Sửa"><i class="bi bi-pencil-square"></i></button>
          <button class="btn-icon" data-act="active" data-id="${s.id}" title="${s.isActive ? 'Ẩn môn học' : 'Kích hoạt lại'}">
            <i class="bi bi-${s.isActive ? 'eye-slash' : 'eye'}"></i>
          </button>
        </td>
      </tr>`
      )
      .join('');
  }

  // ---------- Hộp thoại ----------
  const { moHopThoai, dongHopThoai } = GiaoDien;
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') dongHopThoai('subject-modal');
  });

  function moBieuMau(monHoc) {
    maDangSua = monHoc ? monHoc.id : null;
    $('sm-title').textContent = monHoc ? 'Sửa môn học' : 'Thêm môn học';
    dienBoMon(monHoc ? monHoc.departmentId : null);
    $('s-code').value = monHoc ? monHoc.code : '';
    $('s-name').value = monHoc ? monHoc.name : '';
    $('s-dept').value = monHoc ? String(monHoc.departmentId) : '';
    moHopThoai('subject-modal');
    $('s-code').focus();
  }
  $('add-btn').addEventListener('click', () => moBieuMau(null));

  $('subject-form').addEventListener('submit', async (e) => {
    e.preventDefault();
    const ma = $('s-code').value.trim();
    const ten = $('s-name').value.trim();
    const maBoMon = $('s-dept').value ? Number($('s-dept').value) : null;

    if (!ma) return GiaoDien.loiTruong('s-code', 'Vui lòng nhập mã môn học');
    if (!ten) return GiaoDien.loiTruong('s-name', 'Vui lòng nhập tên môn học');
    if (!maBoMon) return GiaoDien.loiTruong('s-dept', 'Vui lòng chọn bộ môn');

    const nut = $('sm-submit');
    GiaoDien.datTrangThaiTai(nut, true, 'Đang lưu...');
    try {
      if (maDangSua) {
        await API.put(`/api/subjects/${maDangSua}`, { code: ma, name: ten, departmentId: maBoMon });
        GiaoDien.thanhCong('Đã cập nhật môn học');
      } else {
        await API.post('/api/subjects', { code: ma, name: ten, departmentId: maBoMon });
        GiaoDien.thanhCong('Đã thêm môn học');
      }
      dongHopThoai('subject-modal');
      taiDuLieu();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
    } finally {
      GiaoDien.datTrangThaiTai(nut, false);
    }
  });

  // ---------- Ẩn / kích hoạt ----------
  async function doiHoatDong(monHoc) {
    const dangAn = monHoc.isActive;
    const thanhCong = await GiaoDien.xacNhan({
      title: dangAn ? 'Ẩn môn học' : 'Kích hoạt môn học',
      message: dangAn
        ? `Ẩn môn học "${monHoc.name}"? Giáo viên sẽ không chọn được môn này khi soạn đề mới. Các đề đã có không bị ảnh hưởng.`
        : `Kích hoạt lại môn học "${monHoc.name}"?`,
      confirmText: dangAn ? 'Ẩn' : 'Kích hoạt',
      danger: dangAn
    });
    if (!thanhCong) return;

    try {
      await API.put(`/api/subjects/${monHoc.id}/active`, { isActive: !dangAn });
      GiaoDien.thanhCong(dangAn ? 'Đã ẩn môn học' : 'Đã kích hoạt môn học');
      taiDuLieu();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
    }
  }

  $('rows').addEventListener('click', (e) => {
    const nut = e.target.closest('button[data-act]');
    if (!nut) return;
    const monHoc = cacMonHoc.find((s) => s.id === Number(nut.dataset.id));
    if (!monHoc) return;
    if (nut.dataset.act === 'edit') moBieuMau(monHoc);
    else if (nut.dataset.act === 'active') doiHoatDong(monHoc);
  });

  // ---------- Tìm kiếm và lọc ----------
  $('kw').addEventListener('input', GiaoDien.triHoan(taiDuLieu, 300));
  $('f-dept').addEventListener('change', taiDuLieu);
  $('f-status').addEventListener('change', hienThi); // lọc trạng thái không cần gọi lại server
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    $('f-dept').value = '';
    $('f-status').value = '';
    taiDuLieu();
  });

  taiBoMon()
    .then(taiDuLieu)
    .catch((loiGapPhai) => {
      GiaoDien.baoLoi(loiGapPhai.message);
      $('rows').innerHTML =
        `<tr><td colspan="5"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiGapPhai.message)}</div></td></tr>`;
    });
}
